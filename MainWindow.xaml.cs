using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace FadeWriter;

public partial class MainWindow : Window
{
    private readonly LogWriter _log = new();
    private readonly System.Windows.Forms.NotifyIcon _tray;
    private bool _ready;
    private bool _exiting;
    private bool _tuck = true;   // tuck away (minimize) when the window loses focus; the toolbar toggle, on at every launch

    public MainWindow()
    {
        InitializeComponent();
        Web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x15, 0x15, 0x17);

        var icon = AppIcon.CreateTrayIcon();
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = icon,
            Text = "Fade Writer",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(),
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left) ShowFromTray();
        };

        SourceInitialized += (_, _) => UseDarkTitleBar();
        Loaded += async (_, _) => await InitAsync();
        Activated += OnActivated;
        Deactivated += OnDeactivated;
        Closing += OnClosing;
    }

    private System.Windows.Forms.ContextMenuStrip BuildTrayMenu()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        var open = new System.Windows.Forms.ToolStripMenuItem("Open Fade Writer", null, (_, _) => ShowFromTray());
        open.Font = new System.Drawing.Font(open.Font, System.Drawing.FontStyle.Bold);
        menu.Items.Add(open);
        menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem("Open log folder", null, (_, _) => _log.OpenFolder()));
        menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem("About Fade Writer", null, (_, _) => ShowAbout()));
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem("Quit Fade Writer", null, async (_, _) => await QuitAsync()));
        return menu;
    }

    private async Task InitAsync()
    {
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fade Writer", "WebView2");
        var env = await CoreWebView2Environment.CreateAsync(null, dataDir);
        await Web.EnsureCoreWebView2Async(env);

        var core = Web.CoreWebView2;
        var s = core.Settings;
        s.AreBrowserAcceleratorKeysEnabled = false; // no reload / find / print; editing keys still work
        s.IsStatusBarEnabled = false;
        s.IsZoomControlEnabled = false;
#if !DEBUG
        s.AreDevToolsEnabled = false;
#endif

        core.SetVirtualHostNameToFolderMapping(
            "fadewriter.app", Path.Combine(AppContext.BaseDirectory, "wwwroot"),
            CoreWebView2HostResourceAccessKind.Deny);
        core.WebMessageReceived += OnWebMessage;
        core.NavigationCompleted += (_, _) =>
        {
            _ready = true;
            FocusEditor();
        };
        core.Navigate("https://fadewriter.app/index.html");
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            switch (root.GetProperty("type").GetString())
            {
                case "write":
                    _log.Append(root.GetProperty("text").GetString());
                    break;
                case "tuck":
                    _tuck = root.GetProperty("on").GetBoolean();
                    break;
                case "image":
                    _log.AppendImage(root.GetProperty("dataUrl").GetString());
                    break;
                case "openFolder":
                    _log.OpenFolder();
                    break;
            }
        }
        catch (Exception) { }
    }

    /// <summary>Writes everything in the hopper to the log right now.</summary>
    private async Task FlushAsync()
    {
        if (!_ready) return;
        try
        {
            var json = await Web.ExecuteScriptAsync("window.fw ? window.fw.flushAll() : []");
            var texts = JsonSerializer.Deserialize<string[]>(json) ?? [];
            foreach (var t in texts) _log.Append(t);
        }
        catch (Exception) { }
    }

    // Clicking away: write the hopper, then minimize. The text stays and keeps fading.
    private async void OnDeactivated(object? sender, EventArgs e)
    {
        if (_exiting || !IsVisible || WindowState == WindowState.Minimized) return;
        await FlushAsync();                                   // clicking away always writes the hopper
        if (_tuck && !_exiting && IsVisible && !IsActive && WindowState != WindowState.Minimized)
            WindowState = WindowState.Minimized;
    }

    private void OnActivated(object? sender, EventArgs e) => FocusEditor();

    // The window's X: write the hopper and tuck the window into the tray. Quitting is in the tray menu.
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_exiting) return;
        e.Cancel = true;
        await FlushAsync();
        Hide();
    }

    public void ShowFromTray()
    {
        if (_exiting) return;
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        FocusEditor();
    }

    private void ShowAbout()
    {
        ShowFromTray();
        if (_ready) _ = Web.ExecuteScriptAsync("window.fw && window.fw.about()");
    }

    /// <summary>Tray menu → Quit: write the hopper, then really exit. The next start is empty.</summary>
    private async Task QuitAsync()
    {
        if (_exiting) return;
        await FlushAsync();
        AllowExit();
        Application.Current.Shutdown();
    }

    /// <summary>Lets the app close for real (quit, or Windows signing out).</summary>
    public void AllowExit()
    {
        if (_exiting) return;
        _exiting = true;
        _tray.Visible = false;
        _tray.Dispose();
    }

    private void FocusEditor()
    {
        if (!_ready) return;
        Web.Focus();
        _ = Web.ExecuteScriptAsync("window.fw && window.fw.focus()");
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private void UseDarkTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int on = 1;
        DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int));        // DWMWA_USE_IMMERSIVE_DARK_MODE
        int caption = 0x00171515;                                    // #151517 as COLORREF (0x00BBGGRR)
        DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));   // DWMWA_CAPTION_COLOR (Windows 11)
    }
}
