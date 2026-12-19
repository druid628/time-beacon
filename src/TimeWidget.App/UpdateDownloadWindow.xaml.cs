using System.Windows;

namespace TimeWidget.App;

public partial class UpdateDownloadWindow : Window
{
    private readonly CancellationTokenSource _cancellation = new();

    public UpdateDownloadWindow()
    {
        InitializeComponent();
    }

    internal CancellationToken CancellationToken => _cancellation.Token;

    internal void ReportProgress(double progress)
    {
        var percentage = Math.Clamp((int)Math.Round(progress * 100), 0, 100);
        DownloadProgress.Value = percentage;
        ProgressText.Text = $"{percentage}% downloaded";
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        _cancellation.Cancel();
        ProgressText.Text = "Canceling…";
    }

    protected override void OnClosed(EventArgs e)
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
        base.OnClosed(e);
    }
}
