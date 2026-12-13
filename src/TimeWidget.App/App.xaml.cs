using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace TimeWidget.App;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private EventWaitHandle? _activationEvent;
    private CancellationTokenSource? _activationCancellation;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var identity = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))))[..16];
        var mutexName = $@"Local\TimeBeacon-{identity}";
        var eventName = $@"Local\TimeBeacon-Activate-{identity}";

        _instanceMutex = new Mutex(initiallyOwned: true, mutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            SignalExistingInstance(eventName);
            Shutdown();
            return;
        }

        _activationEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            eventName);
        _activationCancellation = new CancellationTokenSource();

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();

        _ = ListenForActivationAsync(
            mainWindow,
            _activationEvent,
            _activationCancellation.Token);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _activationCancellation?.Cancel();
        _activationEvent?.Set();
        _activationEvent?.Dispose();
        _activationCancellation?.Dispose();

        if (_instanceMutex is not null)
        {
            _instanceMutex.ReleaseMutex();
            _instanceMutex.Dispose();
        }

        base.OnExit(e);
    }

    private static void SignalExistingInstance(string eventName)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                using var activationEvent = EventWaitHandle.OpenExisting(eventName);
                activationEvent.Set();
                return;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                Thread.Sleep(50);
            }
        }
    }

    private static async Task ListenForActivationAsync(
        MainWindow mainWindow,
        EventWaitHandle activationEvent,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Run(activationEvent.WaitOne, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            await mainWindow.Dispatcher.InvokeAsync(mainWindow.RevealFromSecondInstance);
        }
    }
}
