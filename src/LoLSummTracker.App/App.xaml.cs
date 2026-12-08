using System.Drawing;
using System.IO;
using System.Windows.Forms;
using LoLSummTracker.App.Interop;
using LoLSummTracker.App.Ui;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Settings;
using Application = System.Windows.Application;
using ShutdownMode = System.Windows.ShutdownMode;

namespace LoLSummTracker.App;

public partial class App : Application
{
    private readonly CancellationTokenSource _shutdown = new();
    private AppController? _controller;
    private OverlayWindow? _overlay;
    private ChampionImageService? _images;
    private NotifyIcon? _tray;
    private Icon? _trayIcon;
    private bool _overlayVisible;
    private bool _borderlessHintShown;

    public bool UseMockData { get; private set; }

    private IMatchDataSource CreateDataSource()
    {
        if (UseMockData)
        {
            return new MockMatchDataSource();
        }

        var pin = RiotCertificatePin.FromEmbeddedResource();
        return new LiveClientDataSource(pin);
    }

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // A background overlay is useless if a single UI-thread fault kills it mid-match. Faults are
        // logged and absorbed; the polling loop already survives its own subscribers.
        DispatcherUnhandledException += (_, args) =>
        {
            DiagnosticsLog.Write($"UNHANDLED (dispatcher): {args.Exception}");
            _tray?.ShowBalloonTip(5000, "Gankable", "A UI error was caught and logged; the app kept running.", ToolTipIcon.Warning);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            DiagnosticsLog.Write($"UNHANDLED (appdomain): {args.ExceptionObject}");

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            DiagnosticsLog.Write($"UNOBSERVED TASK: {args.Exception}");
            args.SetObserved();
        };

        UseMockData = e.Args.Any(arg =>
            string.Equals(arg, "--mock", StringComparison.OrdinalIgnoreCase)
            || string.Equals(arg, "-mock", StringComparison.OrdinalIgnoreCase));

        var store = SettingsStore.ForCurrentUser();
        var controller = new AppController(store, CreateDataSource());
        _controller = controller;

        DiagnosticsLog.Write($"start: source={(UseMockData ? "mock" : "live")}, log={DiagnosticsLog.FilePath}");

        _images = new ChampionImageService();

        var overlay = new OverlayWindow(controller, _images);
        overlay.ApplyOverlayWindowState();
        overlay.RestorePosition();
        _overlay = overlay;

        controller.StateChanged += (_, _) => UpdateOverlayVisibility();
        controller.Notice += (_, text) => _tray?.ShowBalloonTip(1500, "Gankable", text, ToolTipIcon.Info);

        _tray = CreateTray();

        _ = controller.StartAsync(_shutdown.Token);
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        _shutdown.Cancel();
        _controller?.Dispose();
        _images?.Dispose();
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }

        _trayIcon?.Dispose();
        _trayIcon = null;

        base.OnExit(e);
    }

    private NotifyIcon CreateTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show overlay", null, (_, _) => ForceShowOverlay());
        menu.Items.Add("Rune check…", null, (_, _) => ReopenRuneCheck());
        menu.Items.Add("Settings…", null, (_, _) => ShowSettings());
        menu.Items.Add(UseMockData ? "Match data (MOCK)…" : "Match data…", null, (_, _) => ShowMatchData());
        menu.Items.Add("Help…", null, (_, _) => ShowHelp());
        menu.Items.Add("About…", null, (_, _) => ShowAbout());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Shutdown());

        _trayIcon = LoadAppIcon();
        var tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = UseMockData ? "Gankable (MOCK data)" : "Gankable",
            Visible = true,
            ContextMenuStrip = menu,
        };

        tray.DoubleClick += (_, _) => ForceShowOverlay();

        if (UseMockData)
        {
            tray.ShowBalloonTip(4000, "Gankable",
                "Running with MOCK data: a fixed practice roster, not your real match.",
                ToolTipIcon.Warning);
        }

        return tray;
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/AppIcon.ico"));
            if (resource is not null)
            {
                using var stream = resource.Stream;
                using var icon = new Icon(stream);
                return (Icon)icon.Clone();
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            DiagnosticsLog.Write($"app icon load failed: {ex.Message}");
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private void UpdateOverlayVisibility()
    {
        if (_overlay is null || _controller is null)
        {
            return;
        }

        // The game serves a payload before the roster fills in. Showing the window then would put an
        // empty panel on screen until something else happened to re-resolve the roster.
        var shouldShow = _controller.Status == MatchStatus.InMatch && _controller.Enemies.Count > 0;
        if (shouldShow == _overlayVisible)
        {
            return;
        }

        _overlayVisible = shouldShow;
        if (shouldShow)
        {
            _overlay.ShowWithoutActivation();

            if (!_borderlessHintShown)
            {
                _borderlessHintShown = true;
                _tray?.ShowBalloonTip(6000, "Gankable",
                    "Overlay is up. If the game hides it, switch the game to Borderless or Windowed — exclusive fullscreen draws above any overlay.",
                    ToolTipIcon.Info);
            }
        }
        else
        {
            _overlay.Hide();
        }
    }

    private void ForceShowOverlay()
    {
        if (_overlay is null)
        {
            return;
        }

        _overlayVisible = true;
        _overlay.ShowWithoutActivation();
    }

    private void ReopenRuneCheck()
    {
        _controller?.ReopenRuneCheck();
    }

    private void ShowSettings()
    {
        if (_controller is null)
        {
            return;
        }

        var dialog = new SettingsWindow(_controller.Settings);
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _controller.UpdateCancelDebounce(dialog.AcceptedDebounce);
    }

    private void ShowMatchData()
    {
        if (_controller is null)
        {
            return;
        }

        InfoWindow.Create("Match data", DiagnosticsText.Build(_controller)).ShowDialog();
    }

    private static void ShowHelp()
    {
        HelpWindow.Create().ShowDialog();
    }

    private void ShowAbout()
    {
        var body =
            "Gankable\n\n" +
            RiotNotice.Scope + "\n\n" +
            RiotNotice.Disclaimer + "\n\n" +
            $"Base cooldown data: Data Dragon {Core.Game.BaseCooldownTable.GameVersion}\n" +
            $"Cancel debounce: {_controller?.Settings.CancelDebounceMs} ms\n" +
            $"Data source: {(UseMockData ? "MOCK roster (--mock)" : "game client (127.0.0.1:2999)")}";

        InfoWindow.Create("About Gankable", body).ShowDialog();
    }
}

