using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using TimeWidget.App.Persistence;
using TimeWidget.App.Updates;
using TimeWidget.Core.History;

namespace TimeWidget.App;

internal sealed record HistoryDisplayRow(string DayText, string DurationText);

public partial class SettingsWindow : Window
{
    private readonly Func<Task<UpdateCheckResult>> _checkForUpdates;
    private readonly Func<UpdateRelease, Window, Task> _installUpdate;
    private UpdateRelease? _availableUpdate;

    internal SettingsWindow(
        AppSettings settings,
        IReadOnlyList<DailyTotal> history,
        bool showUpdateControls,
        UpdateRelease? availableUpdate,
        Func<Task<UpdateCheckResult>> checkForUpdates,
        Func<UpdateRelease, Window, Task> installUpdate)
    {
        InitializeComponent();

        _checkForUpdates = checkForUpdates;
        _installUpdate = installUpdate;
        _availableUpdate = availableUpdate;

        StartWithWindowsCheckBox.IsChecked = settings.StartWithWindows;
        SelectByTag(IdleThresholdComboBox, settings.IdleThresholdMinutes.ToString(CultureInfo.InvariantCulture));
        SelectByTag(ShortcutComboBox, settings.ShortcutKey);
        SelectByTag(ThemeComboBox, settings.Theme);
        Use24HourCheckBox.IsChecked = settings.Use24HourTime;
        AutomaticUpdateChecksCheckBox.IsChecked = settings.CheckForUpdatesAutomatically;
        AutomaticUpdateChecksCheckBox.Visibility = showUpdateControls
            ? Visibility.Visible
            : Visibility.Collapsed;
        CurrentVersionText.Text = $"Current version: {GitHubUpdateService.CurrentVersion}";
        UpdatesPanel.Visibility = showUpdateControls ? Visibility.Visible : Visibility.Collapsed;
        ShowAvailableUpdate();

        HistoryList.ItemsSource = history
            .OrderByDescending(item => item.Day)
            .Select(item => new HistoryDisplayRow(
                item.Day.ToString("D", CultureInfo.CurrentCulture),
                FormatDuration(TimeSpan.FromSeconds(item.ActiveSeconds))))
            .ToArray();
    }

    internal AppSettings? UpdatedSettings { get; private set; }

    public bool ResetPositionRequested { get; private set; }

    public bool DeleteHistoryRequested { get; private set; }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        UpdatedSettings = new AppSettings
        {
            StartWithWindows = StartWithWindowsCheckBox.IsChecked == true,
            IdleThresholdMinutes = int.Parse(
                SelectedTag(IdleThresholdComboBox),
                CultureInfo.InvariantCulture),
            ShortcutKey = SelectedTag(ShortcutComboBox),
            Theme = SelectedTag(ThemeComboBox),
            Use24HourTime = Use24HourCheckBox.IsChecked == true,
            CheckForUpdatesAutomatically = AutomaticUpdateChecksCheckBox.IsChecked == true
        };
        DialogResult = true;
    }

    private void OnResetPositionClick(object sender, RoutedEventArgs e)
    {
        ResetPositionRequested = true;
    }

    private void OnDeleteHistoryClick(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            this,
            "Delete the daily totals and last-unplug record stored on this computer?",
            "Delete local history",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            DeleteHistoryRequested = true;
            HistoryList.ItemsSource = Array.Empty<HistoryDisplayRow>();
        }
    }

    private async void OnCheckForUpdatesClick(object sender, RoutedEventArgs e)
    {
        CheckForUpdatesButton.IsEnabled = false;
        InstallUpdateButton.Visibility = Visibility.Collapsed;
        UpdateStatusText.Text = "Checking GitHub for updates…";

        try
        {
            var result = await _checkForUpdates();
            _availableUpdate = result.Release;
            if (result.Status == UpdateCheckStatus.UpToDate)
            {
                UpdateStatusText.Text = "TimeBeacon is up to date.";
            }
            else
            {
                ShowAvailableUpdate();
            }
        }
        catch (Exception exception) when (
            exception is HttpRequestException or IOException or InvalidDataException or TaskCanceledException)
        {
            UpdateStatusText.Text =
                "TimeBeacon couldn't check for updates. Check the internet connection and try again later.";
        }
        finally
        {
            CheckForUpdatesButton.IsEnabled = true;
        }
    }

    private async void OnInstallUpdateClick(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is null)
        {
            return;
        }

        InstallUpdateButton.IsEnabled = false;
        await _installUpdate(_availableUpdate, this);
        InstallUpdateButton.IsEnabled = true;
    }

    private void ShowAvailableUpdate()
    {
        if (_availableUpdate is null)
        {
            return;
        }

        UpdateStatusText.Text = $"TimeBeacon {_availableUpdate.Version} is available.";
        InstallUpdateButton.Visibility = Visibility.Visible;
    }

    private static void SelectByTag(ComboBox comboBox, string tag)
    {
        comboBox.SelectedItem = comboBox.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag as string, tag, StringComparison.Ordinal)) ??
            comboBox.Items[0];
    }

    private static string SelectedTag(ComboBox comboBox) =>
        ((ComboBoxItem)comboBox.SelectedItem).Tag as string ?? string.Empty;

    private static string FormatDuration(TimeSpan duration)
    {
        var totalMinutes = Math.Max(0, (int)duration.TotalMinutes);
        return totalMinutes >= 60
            ? $"{totalMinutes / 60}h {totalMinutes % 60}m"
            : $"{totalMinutes}m";
    }
}
