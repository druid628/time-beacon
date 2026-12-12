using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using TimeWidget.App.Persistence;
using TimeWidget.Core.Countdown;
using TimeWidget.Core.Power;
using TimeWidget.Core.ScreenTime;

namespace TimeWidget.App;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x5449;
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint VkT = 0x54;
    private static readonly nint HwndBottom = 1;
    private static readonly nint HwndTopmost = -1;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpShowWindow = 0x0040;

    private readonly DispatcherTimer _tickTimer;
    private readonly DispatcherTimer _temporaryDisplayTimer;
    private readonly Stopwatch _monotonicClock = Stopwatch.StartNew();
    private readonly ScreenTimeEngine _screenTime;
    private readonly CountdownTimer _countdown = new();
    private readonly AppStateStore _stateStore = new();
    private TimeSpan _lastMonotonicElapsed;
    private PowerSnapshot? _previousPower;
    private UnplugRecord? _lastUnplug;
    private TimerExpiredWindow? _expiredWindow;
    private HwndSource? _source;
    private bool _sessionAvailable = true;
    private bool _temporaryForeground;
    private bool _moveMode;
    private DateTimeOffset _lastSaveUtc;
    private DateTimeOffset? _countdownDeadlineUtc;
    private TimeSpan? _countdownOriginalDuration;

    public MainWindow()
    {
        InitializeComponent();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var persisted = _stateStore.Load();
        var initialToday = persisted.Day == today
            ? TimeSpan.FromSeconds(Math.Max(0, persisted.TodaySeconds))
            : TimeSpan.Zero;
        _lastUnplug = persisted.LastUnplug;

        _screenTime = new ScreenTimeEngine(today, TimeSpan.FromMinutes(5), initialToday);

        _tickTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _tickTimer.Tick += OnTick;

        _temporaryDisplayTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        _temporaryDisplayTimer.Tick += (_, _) => ReturnToDesktopLevel();

        _countdown.Expired += (_, _) => ShowExpiredAlert();

        if (persisted.TimerDeadlineUtc is DateTimeOffset deadline &&
            persisted.TimerOriginalSeconds is long originalSeconds &&
            persisted.TimerWindowsSessionId == Process.GetCurrentProcess().SessionId)
        {
            _countdownOriginalDuration = TimeSpan.FromSeconds(originalSeconds);
            _countdownDeadlineUtc = deadline;
            _countdown.Recover(_countdownOriginalDuration.Value, deadline, DateTimeOffset.UtcNow);
        }

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        Closed += OnClosed;

        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _tickTimer.Start();
        ObserveState();
        if (_countdown.Snapshot.Status == CountdownStatus.Expired)
        {
            ShowExpiredAlert();
        }
        ReturnToDesktopLevel();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _source = HwndSource.FromHwnd(handle);
        _source.AddHook(WindowProcedure);

        if (RegisterHotKey(handle, HotkeyId, ModControl | ModAlt, VkT) == 0)
        {
            MessageBox.Show(
                this,
                "Ctrl+Alt+T is already being used by another application. " +
                "The widget will still work, but the shortcut is unavailable.",
                "Shortcut unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _tickTimer.Stop();
        _temporaryDisplayTimer.Stop();
        SaveState();
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;

        var handle = new WindowInteropHelper(this).Handle;
        if (handle != nint.Zero)
        {
            UnregisterHotKey(handle, HotkeyId);
        }

        if (_source is not null)
        {
            _source.RemoveHook(WindowProcedure);
        }
    }

    private void OnTick(object? sender, EventArgs e) => ObserveState();

    private void ObserveState()
    {
        var currentElapsed = _monotonicClock.Elapsed;
        var delta = currentElapsed - _lastMonotonicElapsed;
        _lastMonotonicElapsed = currentElapsed;

        var snapshot = _screenTime.Observe(
            DateOnly.FromDateTime(DateTime.Now),
            delta,
            WindowsSystemMonitor.GetIdleDuration(),
            _sessionAvailable);

        _countdown.Advance(delta);
        ObservePower();
        Render(snapshot);

        if (DateTimeOffset.UtcNow - _lastSaveUtc >= TimeSpan.FromMinutes(1))
        {
            SaveState();
        }
    }

    private void ObservePower()
    {
        var power = WindowsSystemMonitor.GetPowerSnapshot();
        if (_previousPower is { IsOnExternalPower: true } &&
            !power.IsOnExternalPower &&
            power.BatteryPercentage is int percentage)
        {
            _lastUnplug = new UnplugRecord(DateTimeOffset.UtcNow, percentage);
            SaveState();
        }

        _previousPower = power;
        BatteryText.Text = FormatPower(power);
        UnpluggedText.Text = _lastUnplug is null
            ? "Not recorded yet"
            : $"{_lastUnplug.ObservedAtUtc.ToLocalTime():t} at {_lastUnplug.BatteryPercentage}%";
    }

    private void Render(ScreenTimeSnapshot screenTime)
    {
        TodayText.Text = FormatDuration(screenTime.Today);
        SessionText.Text = FormatDuration(screenTime.CurrentSession);

        var timer = _countdown.Snapshot;
        TimerText.Text = timer.Status switch
        {
            CountdownStatus.None => "No timer set",
            CountdownStatus.Running => FormatCountdown(timer.Remaining),
            CountdownStatus.Expired => "Time is up",
            _ => "No timer set"
        };

        CancelTimerButton.Visibility = timer.Status == CountdownStatus.Running
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void OnPresetTimerClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string value } &&
            int.TryParse(value, CultureInfo.InvariantCulture, out var minutes))
        {
            TryStartTimer(minutes);
        }
    }

    private void OnCustomTimerClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(
                CustomMinutesTextBox.Text,
                NumberStyles.None,
                CultureInfo.CurrentCulture,
                out var minutes) ||
            minutes is < 1 or > 180)
        {
            MessageBox.Show(
                this,
                "Enter a whole number from 1 to 180.",
                "Check the timer length",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            CustomMinutesTextBox.Focus();
            CustomMinutesTextBox.SelectAll();
            return;
        }

        TryStartTimer(minutes);
    }

    private void TryStartTimer(int minutes)
    {
        if (_countdown.Snapshot.Status != CountdownStatus.None)
        {
            var replace = MessageBox.Show(
                this,
                "Replace the timer that is already running?",
                "Change timer",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (replace != MessageBoxResult.Yes)
            {
                return;
            }
        }

        _countdown.Start(TimeSpan.FromMinutes(minutes));
        _countdownOriginalDuration = TimeSpan.FromMinutes(minutes);
        _countdownDeadlineUtc = DateTimeOffset.UtcNow + _countdownOriginalDuration.Value;
        SaveState();
        Render(_screenTime.Snapshot());
    }

    private void OnCancelTimerClick(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            this,
            "Cancel the current timer?",
            "Cancel timer",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            _countdown.Cancel();
            _countdownDeadlineUtc = null;
            _countdownOriginalDuration = null;
            SaveState();
            Render(_screenTime.Snapshot());
        }
    }

    private void ShowExpiredAlert()
    {
        if (_expiredWindow is not null)
        {
            return;
        }

        _expiredWindow = new TimerExpiredWindow();
        _expiredWindow.Show();
        _expiredWindow.Activate();
        SaveState();
    }

    private void EndSession()
    {
        _sessionAvailable = false;
        _countdown.EndSession();
        _countdownDeadlineUtc = null;
        _countdownOriginalDuration = null;
        _expiredWindow?.CloseAfterSessionEnd();
        _expiredWindow = null;
        SaveState();
        Render(_screenTime.Observe(
            DateOnly.FromDateTime(DateTime.Now),
            TimeSpan.Zero,
            TimeSpan.Zero,
            sessionAvailable: false));
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            if (e.Reason is SessionSwitchReason.SessionLock or
                SessionSwitchReason.SessionLogoff or
                SessionSwitchReason.ConsoleDisconnect or
                SessionSwitchReason.RemoteDisconnect)
            {
                EndSession();
            }
            else if (e.Reason is SessionSwitchReason.SessionUnlock or
                     SessionSwitchReason.SessionLogon or
                     SessionSwitchReason.ConsoleConnect or
                     SessionSwitchReason.RemoteConnect)
            {
                _sessionAvailable = true;
                _lastMonotonicElapsed = _monotonicClock.Elapsed;
            }
        });
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            if (e.Mode == PowerModes.Suspend)
            {
                EndSession();
            }
            else if (e.Mode == PowerModes.Resume)
            {
                _sessionAvailable = true;
                _lastMonotonicElapsed = _monotonicClock.Elapsed;
            }
            else
            {
                ObservePower();
            }
        });
    }

    private nint WindowProcedure(
        nint hwnd,
        int message,
        nint wParam,
        nint lParam,
        ref bool handled)
    {
        if (message == WmHotkey && wParam == HotkeyId)
        {
            ShowTemporarily();
            handled = true;
        }

        return nint.Zero;
    }

    private void ShowTemporarily()
    {
        _temporaryForeground = true;
        _temporaryDisplayTimer.Stop();
        SetWindowPosition(HwndTopmost);
        Show();
        Activate();
        _temporaryDisplayTimer.Start();
    }

    private void ReturnToDesktopLevel()
    {
        _temporaryDisplayTimer.Stop();
        _temporaryForeground = false;
        SetWindowPosition(HwndBottom);
    }

    private void SetWindowPosition(nint insertAfter)
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle != nint.Zero)
        {
            SetWindowPos(
                handle,
                insertAfter,
                0,
                0,
                0,
                0,
                SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_temporaryForeground && e.Key == Key.Escape)
        {
            ReturnToDesktopLevel();
            e.Handled = true;
        }
    }

    private void OnMoveClick(object sender, RoutedEventArgs e)
    {
        _moveMode = !_moveMode;
        MoveButton.Content = _moveMode ? "Done moving" : "Move";
        Cursor = _moveMode ? Cursors.SizeAll : Cursors.Arrow;
    }

    private void OnWidgetMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_moveMode || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove requires a held primary mouse button; keyboard activation is ignored.
        }
    }

    private void SaveState()
    {
        try
        {
            var screenTime = _screenTime.Snapshot();
            var timerActive = _countdown.Snapshot.Status != CountdownStatus.None;
            _stateStore.Save(new PersistedAppState
            {
                Day = screenTime.Day,
                TodaySeconds = Math.Max(0, (long)screenTime.Today.TotalSeconds),
                LastUnplug = _lastUnplug,
                TimerOriginalSeconds = timerActive
                    ? (long?)_countdownOriginalDuration?.TotalSeconds
                    : null,
                TimerDeadlineUtc = timerActive ? _countdownDeadlineUtc : null,
                TimerWindowsSessionId = timerActive
                    ? Process.GetCurrentProcess().SessionId
                    : null
            });
            _lastSaveUtc = DateTimeOffset.UtcNow;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            // A future settings surface will report persistence health without interrupting the child.
        }
    }

    private static string FormatDuration(TimeSpan duration)
    {
        var totalMinutes = Math.Max(0, (int)duration.TotalMinutes);
        return totalMinutes >= 60
            ? $"{totalMinutes / 60}h {totalMinutes % 60}m"
            : $"{totalMinutes}m";
    }

    private static string FormatCountdown(TimeSpan duration)
    {
        var seconds = Math.Max(0, (int)Math.Ceiling(duration.TotalSeconds));
        return $"{seconds / 60}:{seconds % 60:00} remaining";
    }

    private static string FormatPower(PowerSnapshot power)
    {
        if (!power.HasBattery || power.BatteryPercentage is not int percentage)
        {
            return "Not available";
        }

        var state = power.IsCharging
            ? "Charging"
            : power.IsOnExternalPower ? "Plugged in" : "On battery";
        return $"{percentage}% · {state}";
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int RegisterHotKey(nint window, int id, uint modifiers, uint virtualKey);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int UnregisterHotKey(nint window, int id);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int SetWindowPos(
        nint window,
        nint insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);
}
