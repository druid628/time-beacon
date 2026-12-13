using System.ComponentModel;
using System.Windows;

namespace TimeWidget.App;

public partial class TimerExpiredWindow : Window
{
    private readonly long _actualSessionSeconds;
    private readonly Action<int> _submitEstimate;
    private bool _sessionEnded;
    private bool _submitted;

    public TimerExpiredWindow(
        string? transitionTask,
        long actualSessionSeconds,
        long? submittedEstimateSeconds,
        Action<int> submitEstimate)
    {
        _actualSessionSeconds = Math.Max(0, actualSessionSeconds);
        _submitEstimate = submitEstimate;
        InitializeComponent();

        TransitionText.Text = string.IsNullOrWhiteSpace(transitionTask)
            ? "Your timer has ended."
            : $"Time to: {transitionTask}";

        if (submittedEstimateSeconds is long estimate)
        {
            ShowComparison(Math.Max(0, estimate));
        }
        else
        {
            Loaded += (_, _) => EstimateSlider.Focus();
        }
    }

    public void CloseAfterSessionEnd()
    {
        _sessionEnded = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !_sessionEnded;
        base.OnClosing(e);
    }

    private void OnEstimateChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (EstimateValueText is not null)
        {
            EstimateValueText.Text = FormatDuration(TimeSpan.FromMinutes(e.NewValue));
        }
    }

    private void OnSubmitEstimate(object sender, RoutedEventArgs e)
    {
        if (_submitted)
        {
            return;
        }

        var estimatedMinutes = (int)Math.Round(EstimateSlider.Value / 5) * 5;
        _submitted = true;
        _submitEstimate(estimatedMinutes);
        ShowComparison(estimatedMinutes * 60L);
    }

    private void ShowComparison(long estimatedSeconds)
    {
        _submitted = true;
        EstimatePanel.Visibility = Visibility.Collapsed;
        ComparisonPanel.Visibility = Visibility.Visible;
        EstimatedResultText.Text =
            $"You estimated {FormatDuration(TimeSpan.FromSeconds(estimatedSeconds))}.";
        ActualResultText.Text =
            $"This active-screen session was {FormatDuration(TimeSpan.FromSeconds(_actualSessionSeconds))}.";
    }

    private static string FormatDuration(TimeSpan duration)
    {
        var totalMinutes = Math.Max(0, (int)Math.Round(duration.TotalMinutes));
        if (totalMinutes < 60)
        {
            return totalMinutes == 1 ? "1 minute" : $"{totalMinutes} minutes";
        }

        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        var hourText = hours == 1 ? "1 hour" : $"{hours} hours";
        return minutes == 0
            ? hourText
            : $"{hourText} {minutes} minutes";
    }
}
