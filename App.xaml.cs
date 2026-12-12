using System.Threading;
using System.Windows;

namespace FadeWriter;

public partial class App : Application
{
    private Mutex? _instance;
    private EventWaitHandle? _showSignal;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instance = new Mutex(true, @"Local\FadeWriter.Instance", out bool first);
        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\FadeWriter.Show");

        if (!first)
        {
            // Already running (maybe hidden in the tray): bring that one back instead.
            _showSignal.Set();
            Shutdown();
            return;
        }

        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        var listener = new Thread(() =>
        {
            while (_showSignal.WaitOne())
                Dispatcher.InvokeAsync(() => window.ShowFromTray());
        }) { IsBackground = true };
        listener.Start();

        SessionEnding += (_, _) => window.AllowExit();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }
}
