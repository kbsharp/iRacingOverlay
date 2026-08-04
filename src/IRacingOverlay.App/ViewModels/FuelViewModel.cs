using IRacingOverlay.Core.Settings;
using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Fuel;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Setup;
using IRacingOverlay.Core.Strategy;
using IRacingOverlay.Core.Telemetry;
using GridLength = System.Windows.GridLength;
using GridUnitType = System.Windows.GridUnitType;

namespace IRacingOverlay.App.ViewModels;

/// <summary>
/// Presents the fuel strategy: current fuel and burn, plus fuel-to-finish,
/// the margin the driver will finish with, fuel to add at the next stop, and
/// a save target for making it without stopping.
///
/// Also carries the setup readout and its start-of-session reminder, which used
/// to be a widget of its own. Both are "what is my car running", both are read
/// in the pits rather than at speed, and the standalone panel spent a whole
/// window's worth of chrome on two lines of text - so it lives here now, as a
/// strip that <see cref="OverlaySettings.ShowSetupReminder"/> can switch off.
/// </summary>
public sealed class FuelViewModel : OverlayViewModelBase
{
    private readonly FuelCalculator _fuelCalculator;
    private readonly LapTimeTracker _lapTimeTracker;
    private readonly SetupReminderTracker _setupTracker = new();
    private readonly PitLossTracker _pitLossTracker = new();
    private readonly SaveCostTracker _saveCostTracker = new();
    private readonly StintPaceTracker _stintPaceTracker = new();

    private string _fuelLevelText = TelemetryFormat.Placeholder;
    private string _fuelLapsText = TelemetryFormat.Placeholder;
    private string _averagePerLapText = TelemetryFormat.Placeholder;
    private string _lastLapText = TelemetryFormat.Placeholder;
    private string _raceLapsText = TelemetryFormat.Placeholder;
    private bool _hasStrategy;
    private string _toFinishText = TelemetryFormat.Placeholder;
    private string _marginText = TelemetryFormat.Placeholder;
    private string _marginLabel = string.Empty;
    private bool _willFinish = true;
    private string _addFuelText = TelemetryFormat.Placeholder;
    private string _addStopsText = string.Empty;
    private string _saveTargetText = TelemetryFormat.Placeholder;
    private string _fuelUnitLabel = UnitFormat.FuelLabel(FuelUnit.Liters);

    private bool _hasGauge;
    private bool _showGaugeTick;
    private bool _gaugeClearsTick = true;
    private GridLength _gaugeFillWeight = new(0, GridUnitType.Star);
    private GridLength _gaugeEmptyWeight = new(1, GridUnitType.Star);
    private GridLength _gaugeTickWeight = new(0, GridUnitType.Star);
    private GridLength _gaugeTickRestWeight = new(1, GridUnitType.Star);

    private bool _hasPitWindow;
    private string _pitWindowLapsText = TelemetryFormat.Placeholder;
    private string _pitWindowCountdownText = string.Empty;

    private bool _hasStintPlan;
    private string _stintPlanText = TelemetryFormat.Placeholder;
    private string _stintPlanMoreText = string.Empty;

    private bool _hasStintOutlook;
    private string _stintTrendText = TelemetryFormat.Placeholder;
    private string _stintWorthText = string.Empty;
    private string _stintWorkingText = string.Empty;

    private bool _hasFuelSave;
    private string _fuelSaveCostText = TelemetryFormat.Placeholder;
    private string _fuelSaveAlternativeText = string.Empty;
    private string _fuelSaveWorkingText = string.Empty;

    private bool _hasCautionStop;
    private string _cautionStopCostText = TelemetryFormat.Placeholder;
    private string _cautionStopSavingText = string.Empty;
    private string _cautionStopWorkingText = string.Empty;

    private bool _hasPitExit;
    private string _pitExitPositionText = TelemetryFormat.Placeholder;
    private string _pitExitLostText = string.Empty;
    private string _pitExitCostText = string.Empty;
    private string _pitExitNeighboursText = string.Empty;

    private bool _hasRivalStop;
    private string _rivalStopQuestionText = string.Empty;
    private string _rivalStopOutcomeText = TelemetryFormat.Placeholder;
    private string _rivalStopWorkingText = string.Empty;

    private string _setupNameText = TelemetryFormat.Placeholder;
    private bool _isSetupModified;
    private string _sessionTypeText = "SESSION";
    private bool _isRaceOrQualify;
    private bool _shouldFlash;
    private bool _showSetupReminder = true;

    private FuelUnit _fuelUnit = FuelUnit.Liters;
    private double _safetyMarginLaps = new WidgetTuning().FuelSafetyMarginLaps;
    private SessionMetadata? _metadata;
    private SetupReminderState _setupState = new(string.Empty, false, false, false);
    private TelemetrySnapshot? _lastSnapshot;

    public FuelViewModel(
        FuelCalculator fuelCalculator,
        LapTimeTracker lapTimeTracker,
        string connectedLabel = "Live")
        : base(connectedLabel)
    {
        _fuelCalculator = fuelCalculator;
        _lapTimeTracker = lapTimeTracker;
    }

    public string FuelLevelText
    {
        get => _fuelLevelText;
        private set => SetProperty(ref _fuelLevelText, value);
    }

    /// <summary>Laps of running left in the tank at the current burn.</summary>
    public string FuelLapsText
    {
        get => _fuelLapsText;
        private set => SetProperty(ref _fuelLapsText, value);
    }

    public string AveragePerLapText
    {
        get => _averagePerLapText;
        private set => SetProperty(ref _averagePerLapText, value);
    }

    public string LastLapText
    {
        get => _lastLapText;
        private set => SetProperty(ref _lastLapText, value);
    }

    /// <summary>Whole laps left in the race.</summary>
    public string RaceLapsText
    {
        get => _raceLapsText;
        private set => SetProperty(ref _raceLapsText, value);
    }

    /// <summary>True once fuel-to-finish can be computed (burn + race length known).</summary>
    public bool HasStrategy
    {
        get => _hasStrategy;
        private set => SetProperty(ref _hasStrategy, value);
    }

    public string ToFinishText
    {
        get => _toFinishText;
        private set => SetProperty(ref _toFinishText, value);
    }

    /// <summary>Signed laps of fuel in hand at the finish, e.g. "+2.4" / "-0.8".</summary>
    public string MarginText
    {
        get => _marginText;
        private set => SetProperty(ref _marginText, value);
    }

    public string MarginLabel
    {
        get => _marginLabel;
        private set => SetProperty(ref _marginLabel, value);
    }

    public bool WillFinish
    {
        get => _willFinish;
        private set => SetProperty(ref _willFinish, value);
    }

    public string AddFuelText
    {
        get => _addFuelText;
        private set => SetProperty(ref _addFuelText, value);
    }

    /// <summary>Stops still owed after the next one, e.g. "+1 stop"; empty when a
    /// single stop covers the race. Keeps the capped "add" figure honest.</summary>
    public string AddStopsText
    {
        get => _addStopsText;
        private set => SetProperty(ref _addStopsText, value);
    }

    public string SaveTargetText
    {
        get => _saveTargetText;
        private set => SetProperty(ref _saveTargetText, value);
    }

    /// <summary>"L" or "gal" - bound by the window so the unit shown next to every
    /// figure follows the setting.</summary>
    public string FuelUnitLabel
    {
        get => _fuelUnitLabel;
        private set => SetProperty(ref _fuelUnitLabel, value);
    }

    // ---- Tank gauge --------------------------------------------------------
    //
    // Expressed as Grid star weights rather than pixel widths so the bar
    // follows the tray UI-scale and the panel width without a magic constant
    // to keep in sync.

    /// <summary>False when the sim hasn't reported a tank capacity, which hides
    /// the bar rather than scaling it against a guess.</summary>
    public bool HasGauge
    {
        get => _hasGauge;
        private set => SetProperty(ref _hasGauge, value);
    }

    /// <summary>Whether the fuel-to-finish tick is drawn yet.</summary>
    public bool ShowGaugeTick
    {
        get => _showGaugeTick;
        private set => SetProperty(ref _showGaugeTick, value);
    }

    /// <summary>Green fill when the level clears the tick, red when short - the
    /// same meaning as the margin badge beside it.</summary>
    public bool GaugeClearsTick
    {
        get => _gaugeClearsTick;
        private set => SetProperty(ref _gaugeClearsTick, value);
    }

    public GridLength GaugeFillWeight
    {
        get => _gaugeFillWeight;
        private set => SetProperty(ref _gaugeFillWeight, value);
    }

    public GridLength GaugeEmptyWeight
    {
        get => _gaugeEmptyWeight;
        private set => SetProperty(ref _gaugeEmptyWeight, value);
    }

    public GridLength GaugeTickWeight
    {
        get => _gaugeTickWeight;
        private set => SetProperty(ref _gaugeTickWeight, value);
    }

    public GridLength GaugeTickRestWeight
    {
        get => _gaugeTickRestWeight;
        private set => SetProperty(ref _gaugeTickRestWeight, value);
    }

    // ---- Setup strip -------------------------------------------------------

    public string SetupNameText
    {
        get => _setupNameText;
        private set => SetProperty(ref _setupNameText, value);
    }

    public bool IsSetupModified
    {
        get => _isSetupModified;
        private set => SetProperty(ref _isSetupModified, value);
    }

    public string SessionTypeText
    {
        get => _sessionTypeText;
        private set => SetProperty(ref _sessionTypeText, value);
    }

    public bool IsRaceOrQualify
    {
        get => _isRaceOrQualify;
        private set => SetProperty(ref _isRaceOrQualify, value);
    }

    /// <summary>Whether the setup strip is shown at all - the user's opt-out.</summary>
    public bool ShowSetupReminder
    {
        get => _showSetupReminder;
        private set => SetProperty(ref _showSetupReminder, value);
    }

    /// <summary>True for the first minute of a Qualify/Race session - drives the
    /// panel's pulse. Forced false when the reminder is switched off, so the
    /// animation can't run against a hidden strip.</summary>
    public bool ShouldFlash
    {
        get => _shouldFlash;
        private set => SetProperty(ref _shouldFlash, value);
    }

    /// <summary>
    /// Whether the pit window is shown at all. False while the tank reaches the
    /// finish - there is no stop to place then - and false until the sim has
    /// reported a tank capacity, without which the window's opening edge would be
    /// a guess.
    /// </summary>
    public bool HasPitWindow
    {
        get => _hasPitWindow;
        private set => SetProperty(ref _hasPitWindow, value);
    }

    /// <summary>The laps the next stop can be taken on, e.g. "L18 – L24".</summary>
    public string PitWindowLapsText
    {
        get => _pitWindowLapsText;
        private set => SetProperty(ref _pitWindowLapsText, value);
    }

    /// <summary>Which side of the window the driver is on, e.g. "opens in 3" or
    /// "closes in 2".</summary>
    public string PitWindowCountdownText
    {
        get => _pitWindowCountdownText;
        private set => SetProperty(ref _pitWindowCountdownText, value);
    }

    /// <summary>
    /// Whether the stint plan is shown at all. False unless two or more stops are
    /// left - a one-stop plan would only repeat the pit window's closing lap and
    /// the "add" figure sitting right above it.
    /// </summary>
    public bool HasStintPlan
    {
        get => _hasStintPlan;
        private set => SetProperty(ref _hasStintPlan, value);
    }

    /// <summary>The stops themselves, e.g. "L18 · 62L   L37 · 62L   L54 · 41L".</summary>
    public string StintPlanText
    {
        get => _stintPlanText;
        private set => SetProperty(ref _stintPlanText, value);
    }

    /// <summary>The stops the strip had no room for, e.g. "+4 more"; empty when
    /// they all fit.</summary>
    public string StintPlanMoreText
    {
        get => _stintPlanMoreText;
        private set => SetProperty(ref _stintPlanMoreText, value);
    }

    /// <summary>
    /// Whether the stint outlook is shown at all. False until this stint's own laps
    /// support a trend - six clean ones, and a slope big enough to survive being
    /// rounded to hundredths. A pit stop, a tow or a session change empties it.
    /// </summary>
    public bool HasStintOutlook
    {
        get => _hasStintOutlook;
        private set => SetProperty(ref _hasStintOutlook, value);
    }

    /// <summary>Which way the stint's laps are going, e.g. "+0.14s/lap".</summary>
    public string StintTrendText
    {
        get => _stintTrendText;
        private set => SetProperty(ref _stintTrendText, value);
    }

    /// <summary>How long the stint is worth, e.g. "worth ~19 laps"; empty while the
    /// laps are getting quicker or the lane's cost isn't known.</summary>
    public string StintWorthText
    {
        get => _stintWorthText;
        private set => SetProperty(ref _stintWorthText, value);
    }

    /// <summary>The working behind it, e.g. "lap 12 · 8 laps fitted · vs 29s to pit".</summary>
    public string StintWorkingText
    {
        get => _stintWorkingText;
        private set => SetProperty(ref _stintWorkingText, value);
    }

    /// <summary>
    /// Whether the push-or-save tradeoff is shown at all. False while the fuel in
    /// the tank reaches the finish - there is no decision then - and false until
    /// the driver's own laps have said what saving costs them.
    /// </summary>
    public bool HasFuelSave
    {
        get => _hasFuelSave;
        private set => SetProperty(ref _hasFuelSave, value);
    }

    /// <summary>The whole bill for saving to the flag, e.g. "5.6s" - the figure
    /// that compares directly with a stop.</summary>
    public string FuelSaveCostText
    {
        get => _fuelSaveCostText;
        private set => SetProperty(ref _fuelSaveCostText, value);
    }

    /// <summary>What stopping costs instead, e.g. "vs 29s to pit"; empty until
    /// enough stops have been seen to know.</summary>
    public string FuelSaveAlternativeText
    {
        get => _fuelSaveAlternativeText;
        private set => SetProperty(ref _fuelSaveAlternativeText, value);
    }

    /// <summary>The working behind the headline, e.g. "0.4s/lap slower for 14 laps".</summary>
    public string FuelSaveWorkingText
    {
        get => _fuelSaveWorkingText;
        private set => SetProperty(ref _fuelSaveWorkingText, value);
    }

    /// <summary>
    /// Whether the caution-stop price is shown at all. False unless a full-course
    /// caution is actually out - outside one there is no decision - and false until
    /// stops have been seen under one. On the first caution of a race that means
    /// silence until the lane fills, which is the honest answer: the green figure
    /// would say a yellow stop costs about twice what it does.
    /// </summary>
    public bool HasCautionStop
    {
        get => _hasCautionStop;
        private set => SetProperty(ref _hasCautionStop, value);
    }

    /// <summary>What a stop costs under this caution, e.g. "11s".</summary>
    public string CautionStopCostText
    {
        get => _cautionStopCostText;
        private set => SetProperty(ref _cautionStopCostText, value);
    }

    /// <summary>What stopping now saves against green, e.g. "saves 18s"; empty
    /// until the green cost is known too.</summary>
    public string CautionStopSavingText
    {
        get => _cautionStopSavingText;
        private set => SetProperty(ref _cautionStopSavingText, value);
    }

    /// <summary>The working, e.g. "vs 29s green · 5 caution stops".</summary>
    public string CautionStopWorkingText
    {
        get => _cautionStopWorkingText;
        private set => SetProperty(ref _cautionStopWorkingText, value);
    }

    /// <summary>
    /// Whether the pit-exit projection is shown at all. False outside a race, and
    /// false until enough stops have been observed to know what the lane costs -
    /// the strip is absent rather than showing a guessed figure.
    /// </summary>
    public bool HasPitExit
    {
        get => _hasPitExit;
        private set => SetProperty(ref _hasPitExit, value);
    }

    /// <summary>Projected class position on rejoining, e.g. "P4".</summary>
    public string PitExitPositionText
    {
        get => _pitExitPositionText;
        private set => SetProperty(ref _pitExitPositionText, value);
    }

    /// <summary>Class places the stop gives up, e.g. "▼2"; empty when it costs none.</summary>
    public string PitExitLostText
    {
        get => _pitExitLostText;
        private set => SetProperty(ref _pitExitLostText, value);
    }

    /// <summary>The learned pit loss the projection spent, e.g. "costs 29s".</summary>
    public string PitExitCostText
    {
        get => _pitExitCostText;
        private set => SetProperty(ref _pitExitCostText, value);
    }

    /// <summary>Who you'd land between, e.g. "5.0s behind #12 · 8.0s clear of #7".</summary>
    public string PitExitNeighboursText
    {
        get => _pitExitNeighboursText;
        private set => SetProperty(ref _pitExitNeighboursText, value);
    }

    /// <summary>
    /// Whether the rivals'-stop projection is shown at all. Same gates as the
    /// pit-exit strip above it - a race, and a learned lane cost - plus somebody in
    /// class with a classified gap to price.
    /// </summary>
    public bool HasRivalStop
    {
        get => _hasRivalStop;
        private set => SetProperty(ref _hasRivalStop, value);
    }

    /// <summary>The question, with the car in it, e.g. "IF #63 PITS NOW".</summary>
    public string RivalStopQuestionText
    {
        get => _rivalStopQuestionText;
        private set => SetProperty(ref _rivalStopQuestionText, value);
    }

    /// <summary>Where their stop leaves them, e.g. "4.1s behind you".</summary>
    public string RivalStopOutcomeText
    {
        get => _rivalStopOutcomeText;
        private set => SetProperty(ref _rivalStopOutcomeText, value);
    }

    /// <summary>The rival on the other side and the lane cost it spent, e.g.
    /// "#12 would rejoin 34s behind you · costs them 29s".</summary>
    public string RivalStopWorkingText
    {
        get => _rivalStopWorkingText;
        private set => SetProperty(ref _rivalStopWorkingText, value);
    }

    public override void ApplySessionMetadata(SessionMetadata metadata) => _metadata = metadata;

    public override void ApplySettings(OverlaySettings settings)
    {
        _fuelUnit = settings.Units.Fuel;
        _safetyMarginLaps = settings.Tuning.FuelSafetyMarginLaps;
        _setupTracker.FlashDurationSeconds = settings.Tuning.SetupFlashSeconds;
        ShowSetupReminder = settings.ShowSetupReminder;
        FuelUnitLabel = UnitFormat.FuelLabel(_fuelUnit);

        // Re-render the last frame rather than waiting up to ~66ms for the next
        // one, so the numbers change the instant the setting does. This must not
        // touch the trackers - they're stateful lap detectors, and feeding them
        // the same frame twice is exactly the sort of thing that corrupts a
        // rolling average. Only the formatting and the (pure) strategy are redone.
        if (_lastSnapshot is { } snapshot)
        {
            Render(snapshot, _fuelCalculator.Current);
        }

        // The flash is gated on the setting as well as the tracker, so switching
        // the reminder off stops an already-running pulse rather than waiting for
        // the window to expire.
        ShouldFlash = _showSetupReminder && _setupState.ShouldFlash;
    }

    public override void ApplyTelemetry(TelemetrySnapshot snapshot)
    {
        _lastSnapshot = snapshot;

        _lapTimeTracker.Update(snapshot.Lap, snapshot.SessionTimeSeconds);

        // Stateful, like the lap-time tracker: they watch for lap and pit-road
        // edges, so they belong here rather than in Render, which replays the same
        // frame.
        _pitLossTracker.Update(snapshot);
        var onPitRoad = PlayerOnPitRoad(snapshot);
        _saveCostTracker.Update(
            snapshot.Lap, snapshot.FuelLevelLiters, snapshot.SessionTimeSeconds, onPitRoad);
        _stintPaceTracker.Update(
            snapshot.SessionNum, snapshot.Lap, snapshot.SessionTimeSeconds, onPitRoad);

        Render(snapshot, _fuelCalculator.Update(snapshot.Lap, snapshot.FuelLevelLiters));
        RenderSetup(snapshot);
    }

    /// <summary>Advances the setup reminder. Kept out of <see cref="Render"/>
    /// because the tracker is a stateful session-change detector and
    /// <see cref="ApplySettings"/> re-renders the same frame.</summary>
    private void RenderSetup(TelemetrySnapshot snapshot)
    {
        var sessionType = SessionFormat.ResolveSessionType(_metadata?.SessionTypesByNum, snapshot.SessionNum);

        _setupState = _setupTracker.Update(
            snapshot.SessionNum,
            sessionType,
            _metadata?.PlayerSetupName ?? string.Empty,
            _metadata?.PlayerSetupIsModified ?? false,
            snapshot.SessionTimeSeconds);

        SetupNameText = SetupFormat.DisplayName(_setupState.SetupName);
        IsSetupModified = _setupState.IsModified;
        SessionTypeText = sessionType;
        IsRaceOrQualify = _setupState.IsRaceOrQualify;
        ShouldFlash = _showSetupReminder && _setupState.ShouldFlash;
    }

    private void Render(TelemetrySnapshot snapshot, FuelEstimate estimate)
    {
        var fuel = snapshot.FuelLevelLiters;

        var raceLaps = FuelStrategyCalculator.EstimateRaceLapsRemaining(
            snapshot.SessionLapsRemain,
            snapshot.SessionTimeRemainSeconds,
            _lapTimeTracker.AverageLapTimeSeconds);
        var strategy = FuelStrategyCalculator.Compute(
            fuel, estimate.AverageLitersPerLap, raceLaps, _safetyMarginLaps,
            _metadata?.TankCapacityLiters ?? 0);

        FuelLevelText = UnitFormat.Fuel(fuel, _fuelUnit);
        FuelLapsText = TelemetryFormat.Laps(estimate.EstimatedLapsRemaining);
        AveragePerLapText = UnitFormat.Fuel(estimate.AverageLitersPerLap, _fuelUnit);
        LastLapText = UnitFormat.Fuel(estimate.LastLapLiters, _fuelUnit);

        RaceLapsText = strategy.RaceLapsRemaining is { } laps
            ? ((int)laps).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : TelemetryFormat.Placeholder;

        HasStrategy = strategy.FuelToFinishLiters is not null;
        ToFinishText = UnitFormat.Fuel(strategy.FuelToFinishLiters, _fuelUnit);
        AddFuelText = UnitFormat.Fuel(strategy.FuelToAddLiters, _fuelUnit);
        AddStopsText = FuelStrategyFormat.AdditionalStops(strategy);
        SaveTargetText = UnitFormat.Fuel(strategy.SaveTargetLitersPerLap, _fuelUnit);
        WillFinish = strategy.WillFinish;
        MarginText = strategy.MarginLaps is { } margin ? SessionFormat.Delta(margin) : TelemetryFormat.Placeholder;
        MarginLabel = strategy.WillFinish ? "LAPS SPARE" : "LAPS SHORT";

        RenderGauge(fuel, strategy.FuelToFinishLiters);
        RenderPitWindow(snapshot, strategy, estimate);
        RenderStintOutlook();
        RenderFuelSave(strategy, estimate);
        RenderPitExit(snapshot);
    }

    /// <summary>
    /// Places the next stop in laps, and the ones after it. Pure, like the rest of
    /// Render - the only stateful input is the burn average, which arrives already
    /// computed.
    /// </summary>
    private void RenderPitWindow(
        TelemetrySnapshot snapshot, in FuelStrategy strategy, in FuelEstimate estimate)
    {
        var window = PitWindowCalculator.Compute(
            strategy,
            snapshot.Lap,
            PlayerLapFraction(snapshot),
            snapshot.FuelLevelLiters,
            estimate.AverageLitersPerLap,
            _metadata?.TankCapacityLiters ?? 0,
            _safetyMarginLaps);

        HasPitWindow = window.HasWindow;
        PitWindowLapsText = PitWindowFormat.Laps(window);
        PitWindowCountdownText = PitWindowFormat.Countdown(window);

        // Built on the same window, so the first stop it names is the lap the
        // countdown above is already counting to.
        var plan = StintPlanner.Compute(
            strategy,
            snapshot.Lap,
            PlayerLapFraction(snapshot),
            snapshot.FuelLevelLiters,
            estimate.AverageLitersPerLap,
            _metadata?.TankCapacityLiters ?? 0,
            _safetyMarginLaps);

        HasStintPlan = plan.HasPlan;
        StintPlanText = StintPlanFormat.Stops(plan, _fuelUnit);
        StintPlanMoreText = StintPlanFormat.More(plan);
    }

    /// <summary>
    /// Prices the stint. Pure like the rest of Render - both trackers behind it are
    /// advanced in <see cref="ApplyTelemetry"/>.
    /// </summary>
    private void RenderStintOutlook()
    {
        var outlook = StintOutlookPlanner.Compute(
            _stintPaceTracker.Pace, _pitLossTracker.MedianLossSeconds);

        HasStintOutlook = outlook.HasOutlook;
        StintTrendText = StintOutlookFormat.Trend(outlook);
        StintWorthText = StintOutlookFormat.Worth(outlook);
        StintWorkingText = StintOutlookFormat.Working(outlook);
    }

    /// <summary>How far round the current lap the player is, which keeps the
    /// window's closing lap still instead of creeping back as the tank drains.
    /// Only the per-car arrays carry it.</summary>
    private static double PlayerLapFraction(TelemetrySnapshot snapshot)
    {
        foreach (var car in snapshot.Cars)
        {
            if (car.CarIdx == snapshot.PlayerCarIdx)
            {
                return car.LapDistPct;
            }
        }

        return 0;
    }

    /// <summary>
    /// Prices saving against stopping. Pure, like the pit-exit projection - both
    /// trackers feeding it are updated in <see cref="ApplyTelemetry"/>.
    /// </summary>
    private void RenderFuelSave(in FuelStrategy strategy, in FuelEstimate estimate)
    {
        var plan = FuelSavePlanner.Compute(
            strategy,
            estimate.AverageLitersPerLap,
            _saveCostTracker.Cost,
            _pitLossTracker.MedianLossSeconds,
            _pitLossTracker.FastestLossSeconds,
            _metadata?.TankCapacityLiters ?? 0);

        HasFuelSave = plan.HasPlan;
        FuelSaveCostText = FuelSaveFormat.TotalCost(plan);
        FuelSaveAlternativeText = FuelSaveFormat.Alternative(plan);
        FuelSaveWorkingText = FuelSaveFormat.Working(plan);
    }

    /// <summary>The player's own pit-road state, which the save-cost tracker needs
    /// to throw out in- and out-laps. Only the per-car arrays carry it.</summary>
    private static bool PlayerOnPitRoad(TelemetrySnapshot snapshot)
    {
        foreach (var car in snapshot.Cars)
        {
            if (car.CarIdx == snapshot.PlayerCarIdx)
            {
                return car.OnPitRoad || car.Surface == CarTrackSurface.InPitStall;
            }
        }

        return false;
    }

    /// <summary>
    /// The projection is pure, so it re-renders happily with the rest of the frame -
    /// only the tracker feeding it a pit loss is stateful.
    ///
    /// Under a full-course caution the lane costs what it costs under a caution, so
    /// both "if you pit now" strips spend that figure when it has been learned, and
    /// say so. The stint outlook and push-or-save above deliberately keep the green
    /// one: those are horizon questions about a race that will go green again, not
    /// about the next thirty seconds.
    /// </summary>
    private void RenderPitExit(TelemetrySnapshot snapshot)
    {
        var caution = CautionStopPricer.Compute(
            snapshot.Flags,
            _pitLossTracker.CautionMedianLossSeconds,
            _pitLossTracker.CautionSampleCount,
            _pitLossTracker.MedianLossSeconds);

        HasCautionStop = caution.HasPrice;
        CautionStopCostText = CautionStopFormat.Cost(caution);
        CautionStopSavingText = CautionStopFormat.Saving(caution);
        CautionStopWorkingText = CautionStopFormat.Working(caution);

        // Falls back to the green figure when the caution cost isn't known yet, and
        // the flag travels with it so the readout can't claim a number it didn't use.
        var pitLoss = caution.HasPrice ? caution.LossSeconds : _pitLossTracker.MedianLossSeconds;

        var projection = PitExitProjector.Compute(
            snapshot, _metadata, pitLoss, caution.HasPrice);

        HasPitExit = projection.HasProjection;
        PitExitPositionText = PitExitFormat.Position(projection);
        PitExitLostText = PitExitFormat.PositionsLost(projection);
        PitExitCostText = PitExitFormat.Cost(projection);
        PitExitNeighboursText = PitExitFormat.Neighbours(projection);

        // The same arithmetic pointed at the people the driver is racing.
        var rivals = RivalStopProjector.Compute(
            snapshot, _metadata, pitLoss, caution.HasPrice);

        HasRivalStop = rivals.HasProjection;
        RivalStopQuestionText = RivalStopFormat.Question(rivals);
        RivalStopOutcomeText = RivalStopFormat.Outcome(rivals);
        RivalStopWorkingText = RivalStopFormat.Working(rivals);
    }

    private void RenderGauge(double fuelLiters, double? fuelToFinishLiters)
    {
        var gauge = FuelGaugeCalculator.Compute(
            fuelLiters, _metadata?.TankCapacityLiters ?? 0, fuelToFinishLiters);

        HasGauge = gauge.HasGauge;
        ShowGaugeTick = gauge.ShowTick;
        GaugeClearsTick = gauge.ClearsTick;
        GaugeFillWeight = new GridLength(gauge.FillFraction, GridUnitType.Star);
        GaugeEmptyWeight = new GridLength(1 - gauge.FillFraction, GridUnitType.Star);
        GaugeTickWeight = new GridLength(gauge.TickFraction, GridUnitType.Star);
        GaugeTickRestWeight = new GridLength(1 - gauge.TickFraction, GridUnitType.Star);
    }
}
