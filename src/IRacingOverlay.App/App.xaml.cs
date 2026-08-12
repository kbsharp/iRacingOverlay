using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using IRacingOverlay.App.Controls;
using IRacingOverlay.App.Services;
using IRacingOverlay.App.ViewModels;
using IRacingOverlay.Core.Fuel;
using IRacingOverlay.Core.Hotkeys;
using IRacingOverlay.Core.Settings;
using IRacingOverlay.Core.Telemetry;
using IRacingOverlay.Core.Theme;
using IRacingOverlay.Infrastructure.Telemetry;
using Velopack;

namespace IRacingOverlay.App;

/// <summary>
/// Composition root: builds the telemetry source and view models, marshals
/// background-thread telemetry events onto the dispatcher, and owns the
/// source's and tray icon's lifetime.
///
/// The app runs under <see cref="ShutdownMode.OnExplicitShutdown"/>: closing
/// an overlay window (Alt+F4, a stray click) just hides it via
/// <see cref="HideInsteadOfClose"/>, so the only way to actually end the
/// process is the tray icon's Exit, which routes through
/// <see cref="RequestExit"/>. This exists because the widgets are
/// borderless/topmost with no taskbar entry - they can end up hidden behind
/// a fullscreen game, and previously closing the launching terminal was the
/// only way out.
/// </summary>
public partial class App : System.Windows.Application
{
    private readonly List<OverlayWidget> _widgets = [];
    private ITelemetrySource? _telemetrySource;
    private HotkeyService? _hotkeys;
    private HotkeySuppression? _suppression;
    private TrayIconService? _trayIcon;
    private UpdateService? _updateService;
    private SettingsService? _settingsService;
    private SettingsWindow? _settingsWindow;
    private SingleInstanceGuard? _instanceGuard;
    private string? _recordingPath;
    private bool _isExiting;

    /// <summary>
    /// Whether telemetry is currently connected, which (with the per-widget
    /// toggle) decides what's on screen - see <see cref="WidgetVisibility"/>.
    /// Starts false so a launch with iRacing closed shows nothing but the tray
    /// icon; demo mode sets it true up front, since the simulated source never
    /// raises a connection event.
    /// </summary>
    private bool _isSimConnected;

    /// <summary>
    /// Explicit process entry point (WPF would otherwise generate one from
    /// App.xaml - see the csproj for why we opt out). Velopack must run first:
    /// on install/update/uninstall the app is relaunched with hook arguments,
    /// and <see cref="VelopackApp.Run"/> services those and exits before any
    /// window is created. A normal launch (including <c>--demo</c>) falls
    /// through to the usual startup below. Command-line args are still surfaced
    /// on <see cref="StartupEventArgs.Args"/>, so <see cref="OnStartup"/> is
    /// unaffected by owning Main here.
    /// </summary>
    [STAThread]
    public static void Main()
    {
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var demoMode = e.Args.Contains("--demo", StringComparer.OrdinalIgnoreCase);
        var recordMode = e.Args.Contains("--record", StringComparer.OrdinalIgnoreCase);
        var connectedLabel = demoMode ? "Demo" : "Live";

        // The simulated source is "connected" by definition; the live one only
        // becomes so when iRacing is actually running.
        _isSimConnected = demoMode;

        // Built first: whether this is the installed copy decides both which
        // settings file is ours and which single-instance slot we claim, and both
        // must be settled before anything reads settings or creates a window.
        _updateService = new UpdateService();
        var isInstalled = _updateService.IsInstalled;

        // A second copy of the same flavour would give the user two tray icons,
        // two stacks of widgets, and two writers on one settings file. Exit before
        // any of that exists - and before the guard is stored, so OnExit's dispose
        // can't release the running instance's mutex.
        var guard = SingleInstanceGuard.TryAcquire(isInstalled);
        if (guard is null)
        {
            _isExiting = true;
            Shutdown();
            return;
        }

        _instanceGuard = guard;

        _settingsService = new SettingsService(isInstalled);
        var settings = _settingsService.Current;

        var standingsViewModel = new StandingsViewModel(connectedLabel);
        var relativeViewModel = new RelativeViewModel(connectedLabel);
        var fuelViewModel = new FuelViewModel(new FuelCalculator(), new LapTimeTracker(), connectedLabel);
        var radarViewModel = new RadarViewModel(connectedLabel);
        var deltaViewModel = new DeltaViewModel(connectedLabel);
        var trackMapViewModel = new TrackMapViewModel(connectedLabel);

        var baseSource = demoMode
            ? (ITelemetrySource)new SimulatedTelemetrySource()
            : new IrsdkTelemetrySource();

        // Capture the demo-control interface off the raw source now: the recording
        // wrapper below is not an IDemoControls, so a --demo --record run would
        // otherwise lose the dev panel.
        var demoControls = baseSource as IDemoControls;

        // --record tees every event to a JSONL file for later replay, forwarding
        // them on unchanged - the overlay behaves exactly as without it.
        if (recordMode)
        {
            var recording = RecordingService.Start(baseSource, isInstalled, connectedLabel);
            _telemetrySource = recording.Source;
            _recordingPath = recording.Path;
        }
        else
        {
            _telemetrySource = baseSource;
        }

        // The widget registry: one entry per window, replacing what used to be
        // a set of view models named individually across four event handlers, a
        // window list, and the tray service's parameter list.
        _widgets.AddRange(
        [
            new OverlayWidget(WidgetIds.Standings, "Standings",
                new StandingsWindow { DataContext = standingsViewModel }, standingsViewModel),
            new OverlayWidget(WidgetIds.Relative, "Relative",
                new RelativeWindow { DataContext = relativeViewModel }, relativeViewModel),
            new OverlayWidget(WidgetIds.Fuel, "Fuel",
                new FuelWindow { DataContext = fuelViewModel }, fuelViewModel),
            new OverlayWidget(WidgetIds.Radar, "Radar",
                new RadarWindow { DataContext = radarViewModel }, radarViewModel),
            new OverlayWidget(WidgetIds.Delta, "Delta",
                new DeltaWindow { DataContext = deltaViewModel }, deltaViewModel),
            new OverlayWidget(WidgetIds.TrackMap, "Track Map",
                new TrackMapWindow { DataContext = trackMapViewModel }, trackMapViewModel),
        ]);

        // The one-time welcome card. Built at all only when it's owed - after the
        // first run there is nothing for it to do, so there is no reason for the
        // window to exist. Demo mode always gets it, because the demo *is* the
        // first-run experience and the card has to be reviewable in a running app.
        var welcomeViewModel = BuildWelcomeCard(settings, connectedLabel, demoMode);

        if (demoControls is not null)
        {
            // Demo-only scaffolding: scaled and positioned like a widget, but not
            // offered as a toggle, so it doesn't clutter the settings surface.
            var devControlViewModel = new DevControlViewModel(
                demoControls, () => welcomeViewModel?.ShowForDemo());
            _widgets.Add(new OverlayWidget(
                "DevControlWindow", "Dev Controls",
                new DevControlWindow { DataContext = devControlViewModel },
                ViewModel: null,
                IsConfigurable: false));
        }

        var viewModels = _widgets.Select(w => w.ViewModel).OfType<OverlayViewModelBase>().ToList();

        // Global hotkeys. The suppression state is runtime-only and starts empty
        // (see HotkeySuppression), so a press only ever hides what's on screen
        // now - it never touches the per-widget preferences the tray owns.
        _suppression = new HotkeySuppression(
            _widgets.Where(w => w.IsConfigurable).Select(w => w.Id).ToList());

        _hotkeys = new HotkeyService();
        _hotkeys.Pressed += (_, action) =>
        {
            if (_suppression.Toggle(action))
            {
                ApplySettings(_settingsService!.Current);
            }
        };

        _telemetrySource.TelemetryReceived += (_, snapshot) => Dispatcher.BeginInvoke(() =>
        {
            foreach (var viewModel in viewModels)
            {
                viewModel.ApplyTelemetry(snapshot);
            }
        });
        _telemetrySource.SessionMetadataReceived += (_, metadata) => Dispatcher.BeginInvoke(() =>
        {
            foreach (var viewModel in viewModels)
            {
                viewModel.ApplySessionMetadata(metadata);
            }
        });
        _telemetrySource.ConnectionChanged += (_, connected) => Dispatcher.BeginInvoke(() =>
        {
            _isSimConnected = connected;

            foreach (var viewModel in viewModels)
            {
                viewModel.SetConnectionState(connected);
            }

            // Sim opened or closed: bring the widgets back or take them away.
            ApplySettings(_settingsService!.Current);
        });
        _telemetrySource.ErrorOccurred += (_, exception) => Dispatcher.BeginInvoke(() =>
        {
            foreach (var viewModel in viewModels)
            {
                viewModel.ReportError(exception);
            }
        });

        MainWindow = _widgets.First(w => w.Id == WidgetIds.Relative).Window;

        // Restore each widget to its saved position (falling back to the XAML
        // default when there's no entry or it's off-screen), then show it unless
        // the user has switched it off. Closing is intercepted to hide-not-exit.
        foreach (var widget in _widgets)
        {
            widget.Window.Closing += HideInsteadOfClose;
            TrackResizeGrip(widget);

            if (!widget.ShowsOnDemand)
            {
                RestorePosition(widget.Window);
            }

            if (ShouldShow(widget, settings))
            {
                widget.Window.Show();
            }
        }

        // Push the saved settings through every widget (scale, click-through) and
        // view model (units, tuning), then start tracking moves - wired after the
        // scale-driven resize so it doesn't record a spurious position on launch.
        ApplySettings(settings);
        foreach (var widget in _widgets.Where(w => !w.ShowsOnDemand))
        {
            TrackPosition(widget.Window);
        }

        _settingsService.Changed += (_, updated) =>
        {
            ApplySettings(updated);
            ApplyHotkeys(updated);
        };

        _trayIcon = new TrayIconService(
            _widgets,
            _settingsService,
            ShowSettingsWindow,
            RequestExit,
            () => _ = CheckForUpdatesAsync(manual: true));

        // After the tray icon, because a chord another program already owns has
        // to be reported and the balloon is where that's said.
        ApplyHotkeys(settings);

        // Tell the user a capture is running, and where - a recording that nobody
        // knows is happening is no use, and the file is what they'll send back.
        if (_recordingPath is { } recordingPath)
        {
            _trayIcon.Notify(
                "Recording this session",
                $"Capturing telemetry to {recordingPath}. Exit the app to finish the file.");
        }

        // Re-assert the startup entry if it's meant to be on: an auto-update can
        // move the executable, and the stored path would otherwise go stale.
        if (settings.RunAtStartup)
        {
            StartupService.SetEnabled(true);
        }

        _telemetrySource.Start();

        // Check for a new release in the background once the UI is up. Fire and
        // forget: it must never block startup, and a dev/demo (non-installed)
        // launch no-ops inside the service.
        _ = CheckForUpdatesAsync(manual: false);
    }

    /// <summary>
    /// Builds the one-time welcome card, or nothing if it has already been seen.
    ///
    /// Unlike every other window here, its visibility isn't a preference: the
    /// card goes up when the driver is somewhere they can read it and comes down
    /// for good once they've read it, so the view model announces the answer and
    /// this wires that to <c>Show</c>/<c>Hide</c>. It still joins the widget list,
    /// which is what gets it telemetry and the shared UI scale.
    /// </summary>
    private WelcomeViewModel? BuildWelcomeCard(OverlaySettings settings, string connectedLabel, bool demoMode)
    {
        if (settings.HasSeenWelcome && !demoMode)
        {
            return null;
        }

        var viewModel = new WelcomeViewModel(connectedLabel, alreadySeen: settings.HasSeenWelcome);
        var window = new WelcomeWindow { DataContext = viewModel };

        viewModel.CardVisibilityChanged += (_, visible) =>
        {
            if (visible)
            {
                window.Show();
            }
            else
            {
                window.Hide();
            }
        };

        viewModel.Seen += (_, _) => _settingsService?.SetHasSeenWelcome(true);

        _widgets.Add(new OverlayWidget(
            "WelcomeWindow", "Welcome", window, viewModel,
            IsConfigurable: false, ShowsOnDemand: true));

        return viewModel;
    }

    /// <summary>
    /// Checks GitHub for a newer release and, if found, downloads it and reveals
    /// the tray "restart to install" action. Runs on the UI thread up to the
    /// first await; the Velopack work happens off-thread and the continuation
    /// resumes on the dispatcher, so the tray calls here are UI-thread safe.
    /// <paramref name="manual"/> distinguishes the user-triggered "Check for
    /// updates" (which gives feedback either way) from the silent startup check.
    /// </summary>
    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updateService is null)
        {
            return;
        }

        var result = await _updateService.CheckAndDownloadAsync();

        if (result is { Status: UpdateCheckStatus.Ready, Update: { } update })
        {
            _trayIcon?.ShowUpdateReady(update.TargetFullRelease.Version.ToString(), () => ApplyUpdate(update));
            return;
        }

        // Everything else is only worth interrupting the user for when they asked.
        // A failed check in particular must say so rather than reporting "latest":
        // a silently broken feed is indistinguishable from being up to date, which
        // is how this app shipped three releases nobody could receive.
        if (!manual)
        {
            return;
        }

        _trayIcon?.Notify("iRacing Overlay", result.Status switch
        {
            UpdateCheckStatus.UpToDate => "You're on the latest version.",
            UpdateCheckStatus.NotInstalled =>
                "Auto-update runs in the installed app - this looks like a dev or portable build.",
            _ => "Couldn't check for updates - see update.log in %LocalAppData%\\IRacingOverlay.",
        });
    }

    /// <summary>Installs a downloaded update and restarts the app. Ends the
    /// process, so it's only ever invoked from the user's tray click.</summary>
    private void ApplyUpdate(UpdateInfo update)
    {
        _isExiting = true;              // let shutdown proceed past HideInsteadOfClose
        _settingsService?.SaveNow();    // flush layout before the process restarts
        _trayIcon?.Dispose();           // pull the tray icon before the restart
        _updateService!.ApplyAndRestart(update);
    }

    /// <summary>The only path that actually ends the process.</summary>
    public void RequestExit()
    {
        _isExiting = true;
        Shutdown();
    }

    /// <summary>
    /// Pushes the current settings at every widget: scale, visibility,
    /// click-through, and the units/tuning each view model reads. Called once at
    /// startup and again on every settings change, so there is a single code path
    /// for "make the UI match the settings" rather than one per control.
    /// </summary>
    private void ApplySettings(OverlaySettings settings)
    {
        // The telemetry source isn't a widget, but it's driven by the same
        // settings pass: retune the poll rate live (no-op if unchanged).
        _telemetrySource?.SetRefreshRateHz(settings.TelemetryRefreshHz);

        // Repaint the meaning-hue brushes before touching the widgets. Every widget
        // reaches these through {StaticResource}, so one write per brush recolours
        // all of them at once - live, no restart.
        PaletteService.Apply(
            Resources,
            settings.ColorBlindPalette ? PaletteVariant.ColorBlindFriendly : PaletteVariant.Default);

        foreach (var widget in _widgets)
        {
            if (widget.Window.Content is FrameworkElement root)
            {
                // SizeToContent then refits the window around the scaled content.
                var scale = settings.ScaleFor(widget.Id);
                root.LayoutTransform = new ScaleTransform(scale, scale);
            }

            // The dev panel isn't user-configurable, so it's never hidden or made
            // click-through by a settings change.
            if (widget.IsConfigurable)
            {
                var show = ShouldShow(widget, settings);
                if (show && !widget.Window.IsVisible)
                {
                    widget.Window.Show();
                }
                else if (!show && widget.Window.IsVisible)
                {
                    widget.Window.Hide();
                }

                WindowInterop.SetClickThrough(widget.Window, settings.IsClickThrough(widget.Id));
            }

            widget.ViewModel?.ApplySettings(settings);
        }
    }

    /// <summary>Whether a widget belongs on screen right now: the user's toggle
    /// plus, unless they've opted out, iRacing actually being open - and then
    /// whether a hotkey is currently holding it off. The dev
    /// control panel isn't user-configurable and only exists in demo mode, so it
    /// bypasses the rule entirely; the welcome card answers to its own tracker
    /// rather than to settings, so this never shows it.</summary>
    private bool ShouldShow(OverlayWidget widget, OverlaySettings settings)
        => !widget.ShowsOnDemand
           && (!widget.IsConfigurable
               || (WidgetVisibility.ShouldShow(
                       settings.IsWidgetEnabled(widget.Id), _isSimConnected, settings.HideWhenSimClosed)
                   && _suppression?.IsSuppressed(widget.Id) != true));

    /// <summary>
    /// Re-registers the global hotkeys and reports anything Windows refused.
    ///
    /// A chord another program already owns is the one failure the user can act
    /// on, and the only way they'd otherwise find out is by pressing a key that
    /// does nothing. The service returns an empty list when the bindings haven't
    /// changed, so this is quiet on the settings changes that aren't about
    /// hotkeys - and says it once, not on every scale drag.
    /// </summary>
    private void ApplyHotkeys(OverlaySettings settings)
        => ReportHotkeyFailures(_hotkeys?.Apply(settings) ?? []);

    private void ReportHotkeyFailures(IReadOnlyList<HotkeyFailure> failures)
    {
        if (failures.Count == 0)
        {
            return;
        }

        var chords = string.Join(", ", failures.Select(f => f.Chord));
        _trayIcon?.Notify(
            failures.Count == 1 ? "Hotkey unavailable" : "Hotkeys unavailable",
            failures.All(f => f.AlreadyTaken)
                ? $"{chords} already belongs to another program. Pick a different one in Settings."
                : $"Windows wouldn't take {chords}. Pick a different one in Settings.");
    }

    /// <summary>Opens (or re-focuses) the settings window. Created lazily - most
    /// sessions never open it, and it's the one window that isn't an overlay.</summary>
    private void ShowSettingsWindow()
    {
        if (_settingsService is null)
        {
            return;
        }

        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow
            {
                DataContext = new SettingsViewModel(
                    _settingsService,
                    _widgets.Where(w => w.IsConfigurable).Select(w => (w.Id, w.DisplayName)).ToList()),
            };

            // A normal window, so closing it should just close it - it isn't an
            // overlay that needs the hide-not-exit treatment, it just needs to be
            // rebuilt next time it's opened.
            _settingsWindow.Closed += (_, _) =>
            {
                _settingsWindow = null;
                ReportHotkeyFailures(_hotkeys?.Resume(_settingsService!.Current) ?? []);
            };
        }

        // Let go of every chord while this window is up, or the one combination
        // the user can't record in the key box is the one they already bound -
        // see HotkeyService.Suspend.
        _hotkeys?.Suspend();

        _settingsWindow.Show();
        _settingsWindow.WindowState = WindowState.Normal;
        _settingsWindow.Activate();
    }

    /// <summary>Moves a window to its saved position if there is one and it still
    /// lands on a connected display; otherwise leaves the XAML default so a layout
    /// saved on since-removed hardware can't strand a widget off-screen.</summary>
    private void RestorePosition(Window window)
    {
        if (_settingsService is null
            || !_settingsService.Current.Windows.TryGetValue(WindowKey(window), out var position))
        {
            return;
        }

        var virtualScreen = new LayoutBounds(
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);

        if (LayoutGuard.IsOnScreen(position, virtualScreen))
        {
            window.Left = position.Left;
            window.Top = position.Top;
        }
    }

    /// <summary>
    /// Listens for the corner grip's resize on a widget's window. The grip is a
    /// line of XAML inside the widget and knows nothing about settings or widget
    /// ids; its event bubbles up to the window, where this - the one place that
    /// knows which widget a window is - applies and records the new scale.
    /// A window with no grip (the dev control panel) simply never raises it.
    /// </summary>
    private void TrackResizeGrip(OverlayWidget widget)
        => widget.Window.AddHandler(
            WidgetResizeGrip.ScaleChangedEvent,
            new EventHandler<WidgetScaleEventArgs>((_, e) => ResizeWidget(widget, e)));

    /// <summary>
    /// Applies a scale arrived at by dragging the widget's corner grip.
    ///
    /// The transform is set here rather than by going through
    /// <see cref="ApplySettings"/>, because this fires on every mouse move of the
    /// drag: re-running the full settings pass at frame rate would repaint every
    /// brush and re-push units and tuning into every view model to move one window.
    /// The same reasoning as window dragging, which records positions without
    /// announcing them - so the change is only broadcast once, when the drag ends
    /// and the settings window needs to catch up with it.
    /// </summary>
    private void ResizeWidget(OverlayWidget widget, WidgetScaleEventArgs e)
    {
        if (widget.Window.Content is FrameworkElement root)
        {
            root.LayoutTransform = new ScaleTransform(e.Scale, e.Scale);
        }

        _settingsService?.SetWidgetScale(widget.Id, e.Scale, notify: e.IsFinal);
    }

    /// <summary>Persists a window's position whenever the user drags it (debounced
    /// inside the settings service).</summary>
    private void TrackPosition(Window window)
    {
        var key = WindowKey(window);
        window.LocationChanged += (_, _) => _settingsService?.SetWindowPosition(key, window.Left, window.Top);
    }

    // Stable per-widget settings key: a window's type name is fixed across runs.
    private static string WindowKey(Window window) => window.GetType().Name;

    private void HideInsteadOfClose(object? sender, CancelEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        e.Cancel = true;
        ((Window)sender!).Hide();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _settingsService?.SaveNow();
        _hotkeys?.Dispose();
        _trayIcon?.Dispose();
        _telemetrySource?.Dispose();
        _instanceGuard?.Dispose();
        base.OnExit(e);
    }
}
