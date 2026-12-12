using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TimeWidget.App.Persistence;
using TimeWidget.Core.History;

namespace TimeWidget.App;

internal sealed record HistoryDisplayRow(string DayText, string DurationText);

public partial class SettingsWindow : Window
{
    internal SettingsWindow(AppSettings settings, IReadOnlyList<DailyTotal> history)
    {
        InitializeComponent();

        StartWithWindowsCheckBox.IsChecked = settings.StartWithWindows;
        SelectByTag(IdleThresholdComboBox, settings.IdleThresholdMinutes.ToString(CultureInfo.InvariantCulture));
        SelectByTag(ShortcutComboBox, settings.ShortcutKey);
        SelectByTag(ThemeComboBox, settings.Theme);
        Use24HourCheckBox.IsChecked = settings.Use24HourTime;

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
            Use24HourTime = Use24HourCheckBox.IsChecked == true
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
