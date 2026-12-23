using System.Windows;
using LamekEQ.App.Services;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App;

public partial class App : Application
{
    /// <summary>One instance per data folder, so an isolated development copy can run beside the real one.</summary>
    private static readonly string InstanceKey =
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
            LamekEQ.Core.Profiles.SettingsStore.DefaultDirectory.ToLowerInvariant())))[..16];
    private static readonly string ShowEventName = $@"Local\LamekEQ.ShowWindow.{InstanceKey}";

    private Mutex? _singleInstance;
    private EventWaitHandle? _showEvent;
    private TrayIcon? _tray;
    private MainViewModel? _vm;
    private SettingsWindow? _settingsWindow;

    /// <summary>Unhandled errors go to crash.log in the data folder (and the app keeps running when it can).</summary>
    private static void LogCrash(Exception? ex, string source)
    {
        try
        {
            var dir = LamekEQ.Core.Profiles.SettingsStore.DefaultDirectory;
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "crash.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException) { }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Software rendering: the interface is light, and with some GPU drivers (or while the GPU is busy with other
        // work) hardware-accelerated WPF windows come out completely white. LAMEKEQ_GPU_RENDER=1 turns the GPU back on.
        if (Environment.GetEnvironmentVariable("LAMEKEQ_GPU_RENDER") != "1")
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;

        DispatcherUnhandledException += (_, args) =>
        {
            LogCrash(args.Exception, "UI");
            // Errors after start-up (a failed download, a device quirk…) should not take the sound settings down.
            args.Handled = MainWindow?.IsLoaded == true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogCrash(args.ExceptionObject as Exception, "Background");
        TaskScheduler.UnobservedTaskException += (_, args) => { LogCrash(args.Exception, "Task"); args.SetObserved(); };
        base.OnStartup(e);

        // The uninstaller (installer\LamekEQ.iss), elevated: unhook from Equalizer APO and from Windows start-up.
        if (e.Args.Length == 1 && e.Args[0] == "--uninstall-apo")
        {
            bool ok = true;
            if (ApoLocator.Detect().ConfigPath is { } config) ok = new LamekEQ.Core.Apo.ApoConfigWriter(config).Remove();
            Autostart.Set(false);
            Shutdown(ok ? 0 : 1);
            return;
        }

        // tools\make-icon.ps1: write the application icon from the glyph definition and leave.
        if (e.Args.Length == 2 && e.Args[0] == "--write-icon")
        {
            Glyph.WriteAppIcon(e.Args[1]);
            Shutdown(0);
            return;
        }

        // Elevated helper launched by ApoSetup: do the job and leave.
        if (e.Args.Length == 3 && e.Args[0] == ApoSetup.Argument)
        {
            Shutdown(ApoSetup.RunElevated(e.Args));
            return;
        }

        // First start after the rename from OpenAural: bring the old data folder and the "start with Windows" entry along.
        if (Environment.GetEnvironmentVariable("LAMEKEQ_DATA_DIR") is not { Length: > 0 })
        {
            try { LamekEQ.Core.Profiles.SettingsStore.MigrateLegacyDirectory(LamekEQ.Core.Profiles.SettingsStore.LegacyDirectory, LamekEQ.Core.Profiles.SettingsStore.DefaultDirectory); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { LogCrash(ex, "Migration"); }
            Autostart.MigrateLegacy();
        }

        // Second launch: bring the running instance to the front instead.
        _singleInstance = new Mutex(true, $@"Local\LamekEQ.SingleInstance.{InstanceKey}", out bool first);
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (!first)
        {
            _showEvent.Set();
            Shutdown();
            return;
        }

        // WPF bindings format and parse numbers as en-US unless told otherwise; follow Windows' regional format.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage(
                System.Globalization.CultureInfo.CurrentCulture.IetfLanguageTag)));

        // Demo instance (tools\demo.ps1) and documentation screenshots (tools\capture-media.ps1): made-up outputs and,
        // on first start, demo profiles. Only allowed when settings and Equalizer APO folder are isolated too.
        bool capture = MediaCapture.OutputDirectory is not null;
        if ((capture || DeviceService.Demo) && !MediaCapture.IsSafe) { Shutdown(2); return; }
        if (DeviceService.Demo && !System.IO.File.Exists(LamekEQ.Core.Profiles.SettingsStore.CreateDefault().Path))
            MediaCapture.PrepareDemoSettings();

        _vm = new MainViewModel();
        var window = new MainWindow { DataContext = _vm };
        Action exit = () => { _hapticTestWindow?.Close(); _labWindow?.Close(); _tray?.Dispose(); _vm.Dispose(); Shutdown(); };
        _tray = new TrayIcon(window, _vm, exit);
        if (capture) window.Loaded += async (_, _) => await MediaCapture.RunAsync(window, _vm, exit);
        _vm.SettingsRequested += () => ShowSettings(window);
        _vm.HapticTestRequested += test => ShowHapticTest(window, test);
        _vm.LabRequested += lab => ShowLab(window, lab);
        _vm.HelpRequested += card => ShowHelp(window, card);
        _vm.ExitRequested += exit;
        _vm.WelcomeRequested += () => ShowWelcome(window);
        _vm.TourRequested += () => { _tray?.ShowWindow(); window.StartTour(); };

        var showEvent = _showEvent;
        new Thread(() =>
        {
            while (showEvent.WaitOne()) Dispatcher.BeginInvoke(() => _tray?.ShowWindow());
        }) { IsBackground = true, Name = "Lamek EQ show-window listener" }.Start();

        if (capture || !e.Args.Contains(Autostart.MinimizedArgument)) window.Show();

        // A new install: the start assistant over the window (shown even when started minimized).
        if (!capture && _vm.WelcomeDue)
        {
            if (!window.IsVisible) window.Show();
            window.Dispatcher.BeginInvoke(() => ShowWelcome(window), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
    }

    private WelcomeWindow? _welcome;

    /// <summary>The start assistant (first start, or Settings). Closed in any way, it counts as done.</summary>
    private void ShowWelcome(MainWindow owner)
    {
        if (_welcome is { IsLoaded: true }) { _welcome.Activate(); return; }
        var vm = new WelcomeViewModel(_vm);
        var welcome = new WelcomeWindow(vm);
        if (owner.IsVisible) welcome.Owner = owner;
        bool tour = false;
        vm.Closing += t => { tour = t; welcome.Close(); };
        welcome.Closed += (_, _) =>
        {
            _welcome = null;
            _vm.MarkWelcomeDone();
            if (tour) { _tray?.ShowWindow(); owner.StartTour(); }
        };
        _welcome = welcome;
        welcome.Show();
    }

    private HelpWindow? _helpWindow;

    private void ShowHelp(Window owner, string? cardId)
    {
        if (_helpWindow is not { IsLoaded: true })
        {
            _helpWindow = new HelpWindow();
            if (owner.IsVisible) _helpWindow.Owner = owner;
            _helpWindow.Show();
        }
        _helpWindow.ShowFor(cardId);
        _helpWindow.Activate();
    }

    private HapticTestWindow? _hapticTestWindow;

    private void ShowHapticTest(Window owner, HapticTestViewModel test)
    {
        _hapticTestWindow?.Close(); _labWindow?.Close(); // one at a time: a new one follows the profile now shown
        _hapticTestWindow = new HapticTestWindow(test);
        if (owner.IsVisible) _hapticTestWindow.Owner = owner;
        _hapticTestWindow.Show();
    }

    private Window? _labWindow;

    /// <summary>Hearing fit, blind comparison or 3D stage: one at a time (each takes over the output while open).</summary>
    private void ShowLab(Window owner, ILabViewModel lab)
    {
        _labWindow?.Close();
        _hapticTestWindow?.Close();
        _labWindow = lab switch
        {
            EarFitViewModel e => new EarFitWindow(e),
            BlindTestViewModel b => new BlindTestWindow(b),
            StageViewModel s => new StageWindow(s),
            TasteViewModel t => new TasteWindow(t),
            HistoryViewModel h => new HistoryWindow(h),
            _ => throw new ArgumentException(nameof(lab)),
        };
        if (owner.IsVisible) _labWindow.Owner = owner;
        _labWindow.Show();
    }

    private void ShowSettings(Window owner)
    {
        if (_settingsWindow is { IsLoaded: true }) { _settingsWindow.Activate(); return; }
        _settingsWindow = new SettingsWindow { DataContext = _vm };
        if (owner.IsVisible) _settingsWindow.Owner = owner;
        _settingsWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
