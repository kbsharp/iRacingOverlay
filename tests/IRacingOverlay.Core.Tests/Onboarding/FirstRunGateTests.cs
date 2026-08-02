using IRacingOverlay.Core.Onboarding;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Tests.Onboarding;

public class FirstRunGateTests
{
    private const int PlayerIdx = 0;

    [Fact]
    public void FirstObservation_NotDriving_ShowsTheCard()
    {
        var gate = new FirstRunGate(hasSeenWelcome: false);

        var decision = gate.Observe(isDriving: false);

        Assert.Equal(WelcomeCardAction.Show, decision.Action);
        Assert.False(decision.MarkSeen);
        Assert.True(gate.IsShowing);
    }

    [Fact]
    public void RepeatedObservations_DoNotReShowTheCard()
    {
        var gate = new FirstRunGate(hasSeenWelcome: false);
        gate.Observe(isDriving: false);

        // Fires 30-60 times a second in the app; only the first frame is an event.
        Assert.Equal(WelcomeCardAction.None, gate.Observe(isDriving: false).Action);
        Assert.Equal(WelcomeCardAction.None, gate.Observe(isDriving: false).Action);
    }

    [Fact]
    public void AlreadySeen_NeverShowsAgain()
    {
        var gate = new FirstRunGate(hasSeenWelcome: true);

        Assert.Equal(WelcomeDecision.Nothing, gate.Observe(isDriving: false));
        Assert.Equal(WelcomeDecision.Nothing, gate.Observe(isDriving: true));
        Assert.Equal(WelcomeDecision.Nothing, gate.Dismiss());
        Assert.False(gate.IsShowing);
    }

    [Fact]
    public void DrivingOffWithTheCardUp_HidesItAndRetiresIt()
    {
        var gate = new FirstRunGate(hasSeenWelcome: false);
        gate.Observe(isDriving: false);

        var decision = gate.Observe(isDriving: true);

        Assert.Equal(WelcomeCardAction.Hide, decision.Action);
        Assert.True(decision.MarkSeen);
        Assert.True(gate.HasBeenSeen);
        Assert.False(gate.IsShowing);

        // And it stays gone when they come back in.
        Assert.Equal(WelcomeCardAction.None, gate.Observe(isDriving: false).Action);
    }

    [Fact]
    public void StartedWhileDriving_StaysPendingUntilThePits()
    {
        var gate = new FirstRunGate(hasSeenWelcome: false);

        // Installed mid-race: never interrupt, but don't spend the card either.
        Assert.Equal(WelcomeCardAction.None, gate.Observe(isDriving: true).Action);
        Assert.False(gate.HasBeenSeen);

        Assert.Equal(WelcomeCardAction.Show, gate.Observe(isDriving: false).Action);
    }

    [Fact]
    public void Dismiss_HidesTheCardAndRetiresIt()
    {
        var gate = new FirstRunGate(hasSeenWelcome: false);
        gate.Observe(isDriving: false);

        var decision = gate.Dismiss();

        Assert.Equal(WelcomeCardAction.Hide, decision.Action);
        Assert.True(decision.MarkSeen);
        Assert.True(gate.HasBeenSeen);
    }

    [Fact]
    public void Dismiss_BeforeItWasEverShown_StillRecordsIt()
    {
        var gate = new FirstRunGate(hasSeenWelcome: false);

        var decision = gate.Dismiss();

        Assert.Equal(WelcomeCardAction.None, decision.Action);
        Assert.True(decision.MarkSeen);
        Assert.Equal(WelcomeCardAction.None, gate.Observe(isDriving: false).Action);
    }

    [Fact]
    public void IsDriving_OutOnTrack_IsTrue()
        => Assert.True(FirstRunGate.IsDriving(Snapshot(onTrack: true, Car(PlayerIdx, onPitRoad: false))));

    [Fact]
    public void IsDriving_InThePitLane_IsFalse()
        => Assert.False(FirstRunGate.IsDriving(Snapshot(onTrack: true, Car(PlayerIdx, onPitRoad: true))));

    [Fact]
    public void IsDriving_InTheGarage_IsFalse()
        => Assert.False(FirstRunGate.IsDriving(Snapshot(onTrack: false, Car(PlayerIdx, onPitRoad: false))));

    [Fact]
    public void IsDriving_PlayerCarMissingFromTheField_TakesTheSimsWord()
    {
        // The roster hasn't caught up: assume driving and wait for a quieter frame,
        // rather than putting a card up over the track on a guess.
        Assert.True(FirstRunGate.IsDriving(Snapshot(onTrack: true, Car(7, onPitRoad: false))));
        Assert.False(FirstRunGate.IsDriving(Snapshot(onTrack: false, Car(7, onPitRoad: false))));
    }

    private static CarTelemetry Car(int carIdx, bool onPitRoad) =>
        new(
            CarIdx: carIdx,
            Lap: 3,
            LapDistPct: 0.4f,
            EstTimeSeconds: 40,
            OnPitRoad: onPitRoad,
            Surface: onPitRoad ? CarTrackSurface.ApproachingPits : CarTrackSurface.OnTrack,
            Position: 1,
            ClassPosition: 1,
            LapsCompleted: 2,
            BestLapTimeSeconds: 90,
            LastLapTimeSeconds: 91,
            F2TimeSeconds: 0);

    private static TelemetrySnapshot Snapshot(bool onTrack, params CarTelemetry[] cars) =>
        new()
        {
            SessionTimeSeconds = 600,
            SessionNum = 1,
            SessionTimeRemainSeconds = 1800,
            SessionLapsRemain = 20,
            Lap = 3,
            FuelLevelLiters = 40,
            SpeedMetersPerSecond = 50,
            Gear = 4,
            IsOnTrack = onTrack,
            PlayerCarIdx = PlayerIdx,
            AirTempC = 20,
            TrackTempC = 30,
            Wetness = TrackWetness.Dry,
            BrakeBiasPct = 52,
            IncidentCount = 0,
            CarLeftRight = CarLeftRight.Clear,
            Cars = cars,
        };
}
