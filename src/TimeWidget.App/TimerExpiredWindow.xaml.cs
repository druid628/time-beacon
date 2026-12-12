using System.ComponentModel;
using System.Windows;

namespace TimeWidget.App;

public partial class TimerExpiredWindow : Window
{
    private bool _sessionEnded;

    public TimerExpiredWindow()
    {
        InitializeComponent();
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
}
