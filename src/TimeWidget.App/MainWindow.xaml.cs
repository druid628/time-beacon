using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using TimeWidget.App.Persistence;
using TimeWidget.App.Updates;
using TimeWidget.Core.Countdown;
using TimeWidget.Core.History;
using TimeWidget.Core.Power;
using TimeWidget.Core.ScreenTime;
using TimeWidget.Core.TimeAwareness;
using TimeWidget.Core.Updates;

namespace TimeWidget.App;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x5449;
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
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
    private readonly AppSettingsStore _settingsStore = new();
    private readonly GitHubUpdateService _updateService = new();
    private readonly DailyHistoryLedger _history;
    private readonly TimeReflectionLedger _reflections;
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
    private string? _transitionTask;
    private long? _capturedActualSessionSeconds;
    private long? _submittedEstimateSeconds;
    private Guid? _submittedReflectionId;
    private AppSettings _settings;
    private uint? _registeredHotkeyKey;
    private UpdateRelease? _pendingUpdate;
    private Task<UpdateCheckResult>? _activeUpdateCheck;

    public MainWindow()
    {
        InitializeComponent();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var persisted = _stateStore.Load();
        _history = new DailyHistoryLedger(persisted.History);
        _reflections = new TimeReflectionLedger(persisted.TimeReflections);
        _reflections.Prune(today);
        if (persisted.Day != default && persisted.Day != today && persisted.TodaySeconds > 0)
        {
            ArchiveDay(persisted.Day, TimeSpan.FromSeconds(persisted.TodaySeconds));
        }

        PruneHistory(today);

        _settings = _settingsStore.Load();
        StartupManager.SetEnabled(_settings.StartWithWindows);
        _settings = _settings with { StartWithWindows = StartupManager.IsEnabled() };
        ApplyTheme();
        var initialToday = persisted.Day == today
            ? TimeSpan.FromSeconds(Math.Max(0, persisted.TodaySeconds))
            : TimeSpan.Zero;
        var initialSession = persisted.Day == today &&
                             persisted.ActiveWindowsSessionId == Process.GetCurrentProcess().SessionId
            ? TimeSpan.FromSeconds(Math.Max(0, persisted.CurrentSessionSeconds))
            : TimeSpan.Zero;
        _lastUnplug = persisted.LastUnplug;

        _screenTime = new ScreenTimeEngine(
            today,
            TimeSpan.FromMinutes(_settings.IdleThresholdMinutes),
            initialToday,
            initialSession);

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
            _transitionTask = TransitionTask.Normalize(persisted.TimerTransitionTask);
            _capturedActualSessionSeconds = persisted.CapturedActualSessionSeconds;
            _submittedEstimateSeconds = persisted.SubmittedEstimateSeconds;
            _submittedReflectionId = persisted.SubmittedReflectionId;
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
        RestorePosition();
        ObserveState();
        if (_countdown.Snapshot.Status == CountdownStatus.Expired)
        {
            ShowExpiredAlert();
        }
        ReturnToDesktopLevel();
        _ = CheckForUpdatesIfDueAsync();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _source = HwndSource.FromHwnd(handle);
        _source.AddHook(WindowProcedure);

        RegisterConfiguredHotkey(handle, showError: true);
    }

    private void RegisterConfiguredHotkey(nint handle, bool showError)
    {
        if (_registeredHotkeyKey is not null)
        {
            UnregisterHotKey(handle, HotkeyId);
            _registeredHotkeyKey = null;
        }

        var virtualKey = _settings.ShortcutKey[0];
        if (RegisterHotKey(handle, HotkeyId, ModControl | ModAlt, virtualKey) != 0)
        {
            _registeredHotkeyKey = virtualKey;
            return;
        }

        if (showError)
        {
            MessageBox.Show(
                this,
                $"Ctrl+Alt+{_settings.ShortcutKey} is already being used by another application. " +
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

        var localDay = DateOnly.FromDateTime(DateTime.Now);
        var before = _screenTime.Snapshot();
        var snapshot = _screenTime.Observe(
            localDay,
            delta,
            WindowsSystemMonitor.GetIdleDuration(),
            _sessionAvailable);

        if (before.Day != snapshot.Day)
        {
            ArchiveDay(before.Day, before.Today);
            PruneHistory(snapshot.Day);
        }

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
            : $"{FormatTime(_lastUnplug.ObservedAtUtc.ToLocalTime())} at {_lastUnplug.BatteryPercentage}%";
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
        ActiveTransitionTaskText.Text = _transitionTask is null
            ? string.Empty
            : $"Then: {_transitionTask}";
        ActiveTransitionTaskText.Visibility = timer.Status != CountdownStatus.None && _transitionTask is not null
            ? Visibility.Visible
            : Visibility.Collapsed;
        ShortcutHelpText.Text =
            $"Press Ctrl+Alt+{_settings.ShortcutKey} to check this widget from anywhere.";
        RefreshUpdateAvailability();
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
        _transitionTask = TransitionTask.Normalize(TransitionTaskTextBox.Text);
        _capturedActualSessionSeconds = null;
        _submittedEstimateSeconds = null;
        _submittedReflectionId = null;
        TransitionTaskTextBox.Clear();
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
            ClearTimerReflectionState();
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

        _capturedActualSessionSeconds ??=
            Math.Max(0, (long)_screenTime.Snapshot().CurrentSession.TotalSeconds);
        SaveState();

        _expiredWindow = new TimerExpiredWindow(
            _transitionTask,
            _capturedActualSessionSeconds.Value,
            _submittedEstimateSeconds,
            SubmitTimeEstimate);
        _expiredWindow.Show();
        _expiredWindow.Activate();
    }

    private void SubmitTimeEstimate(int estimatedMinutes)
    {
        if (_submittedEstimateSeconds is not null ||
            _capturedActualSessionSeconds is not long actualSeconds ||
            _countdownOriginalDuration is not TimeSpan timerDuration)
        {
            return;
        }

        var estimatedSeconds = Math.Clamp(estimatedMinutes, 5, 300) * 60L;
        var reflectionId = _submittedReflectionId ?? Guid.NewGuid();
        _submittedReflectionId = reflectionId;
        _submittedEstimateSeconds = estimatedSeconds;
        _reflections.Add(new TimeReflectionRecord(
            reflectionId,
            DateTimeOffset.UtcNow,
            estimatedSeconds,
            actualSeconds,
            Math.Max(0, (long)timerDuration.TotalSeconds),
            _transitionTask));
        _reflections.Prune(DateOnly.FromDateTime(DateTime.Now));
        SaveState();
    }

    private void EndSession()
    {
        _sessionAvailable = false;
        _countdown.EndSession();
        _countdownDeadlineUtc = null;
        _countdownOriginalDuration = null;
        ClearTimerReflectionState();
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

    internal void RevealFromSecondInstance() => ShowTemporarily();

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
            SaveWidgetPosition();
        }
        catch (InvalidOperationException)
        {
            // DragMove requires a held primary mouse button; keyboard activation is ignored.
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var timerInactive = _countdown.Snapshot.Status == CountdownStatus.None;
        var window = new SettingsWindow(
            _settings,
            _history.Entries,
            timerInactive,
            timerInactive ? _pendingUpdate : null,
            CheckForUpdatesNowAsync,
            DownloadAndInstallUpdateAsync)
        {
            Owner = this
        };

        if (window.ShowDialog() != true || window.UpdatedSettings is not AppSettings updated)
        {
            return;
        }

        _settings = updated with
        {
            WidgetLeft = _settings.WidgetLeft,
            WidgetTop = _settings.WidgetTop,
            LastUpdateCheckUtc = _settings.LastUpdateCheckUtc
        };

        StartupManager.SetEnabled(_settings.StartWithWindows);
        _settings = _settings with { StartWithWindows = StartupManager.IsEnabled() };
        _screenTime.ChangeIdleThreshold(TimeSpan.FromMinutes(_settings.IdleThresholdMinutes));
        ApplyTheme();

        var handle = new WindowInteropHelper(this).Handle;
        RegisterConfiguredHotkey(handle, showError: true);

        if (window.DeleteHistoryRequested)
        {
            _history.Clear();
            _reflections.Clear();
            _lastUnplug = null;
            _screenTime.ClearRecordedTime();
        }

        if (window.ResetPositionRequested)
        {
            ResetPosition();
        }

        SaveSettings();
        SaveState();
        Render(_screenTime.Snapshot());
        ObservePower();
    }

    private async void OnUpdateAvailableClick(object sender, RoutedEventArgs e)
    {
        if (_pendingUpdate is not null)
        {
            await DownloadAndInstallUpdateAsync(_pendingUpdate, this);
        }
    }

    private async Task CheckForUpdatesIfDueAsync()
    {
        var now = DateTimeOffset.UtcNow;
        if (!UpdatePolicy.IsAutomaticCheckDue(
                _settings.CheckForUpdatesAutomatically,
                _settings.LastUpdateCheckUtc,
                now))
        {
            return;
        }

        try
        {
            await CheckForUpdatesNowAsync();
        }
        catch (Exception exception) when (
            exception is HttpRequestException or IOException or InvalidDataException or TaskCanceledException)
        {
            // Automatic checks are quiet. A manual check in Settings explains connection failures.
        }
    }

    private async Task<UpdateCheckResult> CheckForUpdatesNowAsync()
    {
        if (_activeUpdateCheck is not null)
        {
            return await _activeUpdateCheck;
        }

        _settings = _settings with { LastUpdateCheckUtc = DateTimeOffset.UtcNow };
        SaveSettings();
        _activeUpdateCheck = _updateService.CheckAsync(CancellationToken.None);

        try
        {
            var result = await _activeUpdateCheck;
            _pendingUpdate = result.Release;
            RefreshUpdateAvailability();
            return result;
        }
        finally
        {
            _activeUpdateCheck = null;
        }
    }

    private void RefreshUpdateAvailability()
    {
        var safeToShow = UpdatePolicy.CanPresentUpdate(
            _sessionAvailable,
            _countdown.Snapshot.Status == CountdownStatus.None);
        UpdateAvailableButton.Visibility = safeToShow && _pendingUpdate is not null
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private async Task DownloadAndInstallUpdateAsync(UpdateRelease release, Window owner)
    {
        if (_countdown.Snapshot.Status != CountdownStatus.None || !_sessionAvailable)
        {
            RefreshUpdateAvailability();
            return;
        }

        var confirmation = MessageBox.Show(
            owner,
            $"Download and install TimeBeacon {release.Version}?\n\n" +
            "TimeBeacon will close, install the update, and open again. " +
            "Windows may show an unknown-publisher notice until release signing is configured.",
            "Update TimeBeacon",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        var progressWindow = new UpdateDownloadWindow { Owner = owner };
        var ownerWasEnabled = owner.IsEnabled;
        owner.IsEnabled = false;
        progressWindow.Show();

        try
        {
            var progress = new Progress<double>(progressWindow.ReportProgress);
            var installerPath = await _updateService.DownloadInstallerAsync(
                release,
                progress,
                progressWindow.CancellationToken);

            if (_countdown.Snapshot.Status != CountdownStatus.None || !_sessionAvailable)
            {
                return;
            }

            SaveState();
            SaveSettings();
            Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/SILENT /CLOSEAPPLICATIONS /NORESTART /CURRENTUSER /TIMEBEACONUPDATE",
                UseShellExecute = true
            });
            Application.Current.Shutdown();
        }
        catch (OperationCanceledException)
        {
            // Canceling a download is a normal, reversible user action.
        }
        catch (Exception exception) when (
            exception is HttpRequestException or IOException or InvalidDataException or
                UnauthorizedAccessException or Win32Exception)
        {
            MessageBox.Show(
                owner,
                "TimeBeacon couldn't download or verify the update. Nothing was installed. " +
                "Please check the connection and try again later.",
                "Update not installed",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        finally
        {
            if (progressWindow.IsVisible)
            {
                progressWindow.Close();
            }

            owner.IsEnabled = ownerWasEnabled;
        }
    }

    private void RestorePosition()
    {
        if (_settings.WidgetLeft is not double left || _settings.WidgetTop is not double top)
        {
            ResetPosition();
            return;
        }

        var workArea = SystemParameters.WorkArea;
        var maximumLeft = Math.Max(workArea.Left, workArea.Right - ActualWidth);
        var maximumTop = Math.Max(workArea.Top, workArea.Bottom - ActualHeight);
        Left = Math.Clamp(left, workArea.Left, maximumLeft);
        Top = Math.Clamp(top, workArea.Top, maximumTop);
    }

    private void ResetPosition()
    {
        var workArea = SystemParameters.WorkArea;
        Left = Math.Max(workArea.Left, workArea.Right - ActualWidth - 24);
        Top = Math.Max(workArea.Top, workArea.Bottom - ActualHeight - 24);
        SaveWidgetPosition();
    }

    private void SaveWidgetPosition()
    {
        _settings = _settings with { WidgetLeft = Left, WidgetTop = Top };
        SaveSettings();
    }

    private void SaveSettings()
    {
        try
        {
            _settingsStore.Save(_settings);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            // Keep the widget usable if the user's profile is temporarily read-only.
        }
    }

    private void ApplyTheme()
    {
        var theme = _settings.Theme;
        if (theme == "System")
        {
            using var personalization = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            theme = personalization?.GetValue("AppsUseLightTheme") is 0 ? "Dark" : "Light";
        }

        var dark = theme == "Dark";
        SetBrush("SurfaceBrush", dark ? "#FF202124" : "#FFF7F4EE");
        SetBrush("ContentBrush", dark ? "#FFF1F3F4" : "#FF202124");
        SetBrush("MutedBrush", dark ? "#FFBDC1C6" : "#FF5F6368");
        SetBrush("AccentBrush", dark ? "#FF8AB4D5" : "#FF315B7D");
    }

    private static void SetBrush(string resourceKey, string color)
    {
        var parsed = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color);
        Application.Current.Resources[resourceKey] = new System.Windows.Media.SolidColorBrush(parsed);
    }

    private void ArchiveDay(DateOnly day, TimeSpan total)
    {
        if (total <= TimeSpan.Zero)
        {
            return;
        }

        _history.Archive(day, total);
    }

    private void PruneHistory(DateOnly today)
    {
        _history.Prune(today);
    }

    private void ClearTimerReflectionState()
    {
        _transitionTask = null;
        _capturedActualSessionSeconds = null;
        _submittedEstimateSeconds = null;
        _submittedReflectionId = null;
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
                CurrentSessionSeconds = Math.Max(0, (long)screenTime.CurrentSession.TotalSeconds),
                ActiveWindowsSessionId = _sessionAvailable
                    ? Process.GetCurrentProcess().SessionId
                    : null,
                LastUnplug = _lastUnplug,
                TimerOriginalSeconds = timerActive
                    ? (long?)_countdownOriginalDuration?.TotalSeconds
                    : null,
                TimerDeadlineUtc = timerActive ? _countdownDeadlineUtc : null,
                TimerWindowsSessionId = timerActive
                    ? Process.GetCurrentProcess().SessionId
                    : null,
                TimerTransitionTask = timerActive ? _transitionTask : null,
                CapturedActualSessionSeconds = timerActive ? _capturedActualSessionSeconds : null,
                SubmittedEstimateSeconds = timerActive ? _submittedEstimateSeconds : null,
                SubmittedReflectionId = timerActive ? _submittedReflectionId : null,
                History = _history.Entries.ToArray(),
                TimeReflections = _reflections.Entries.ToArray()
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

    private string FormatTime(DateTimeOffset value) =>
        value.ToString(_settings.Use24HourTime ? "HH:mm" : "t", CultureInfo.CurrentCulture);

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
