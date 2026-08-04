using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Strategy;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Tests.Strategy;

public class RivalStopProjectorTests
{
    private const int PlayerIdx = 0;
    private const double PitLoss = 30.0;

    [Fact]
    public void UnderCaution_SpendsTheCautionCostWithoutRepeatingTheQualifier()
    {
        // The flag is carried, but the working line stays unqualified: it already
        // runs to the panel's width with a second car on it, and the player's own
        // strip three lines above says "under yellow" beside the same figure.
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 25));

        var caution = RivalStopProjector.Compute(snapshot, Roster(), 11, underCaution: true);

        Assert.True(caution.UnderCaution);
        Assert.Equal(11, caution.PitLossSeconds);
        Assert.Equal("costs them 11s", RivalStopFormat.Working(caution));
    }

    [Fact]
    public void RivalAhead_RejoinsBehindWhenTheLaneCostsMoreThanTheirLead()
    {
        // Player 50s off the leader, #1 is 25s ahead of them. A 30s stop leaves #1
        // five seconds the wrong side of the player - the answer that says the
        // undercut can be covered.
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.True(result.HasProjection);
        Assert.Equal("1", result.Nearest.CarNumber);
        Assert.True(result.Nearest.IsAheadNow);
        Assert.False(result.Nearest.ReJoinsAhead);
        Assert.Equal(5, result.Nearest.GapAfterStopSeconds, 3);
        Assert.Equal(30, result.PitLossSeconds);
    }

    [Fact]
    public void RivalFarEnoughAhead_StaysAheadEvenAfterStopping()
    {
        // 40s up the road against a 30s lane: they stop and are still ten seconds
        // ahead. That is the version of this that says stop covering them.
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 10));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.True(result.Nearest.ReJoinsAhead);
        Assert.Equal(-10, result.Nearest.GapAfterStopSeconds, 3);
    }

    [Fact]
    public void TheCarAheadLeads_WithTheOneBehindOnTheSecondLine()
    {
        // Covering an undercut is what the strip is for, so the rival ahead is the
        // headline even when someone behind is nearer in seconds.
        var snapshot = Snapshot(
            Car(PlayerIdx, f2: 50),
            Car(1, f2: 25),   // 25s ahead
            Car(2, f2: 52));  // 2s behind

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.Equal("1", result.Nearest.CarNumber);
        Assert.Equal("2", result.Second!.Value.CarNumber);
        Assert.Equal(32, result.Second.Value.GapAfterStopSeconds, 3);
    }

    [Fact]
    public void NearestOnEachSide_NotTheWholeClass()
    {
        // Two is a call; twelve is a spreadsheet.
        var snapshot = Snapshot(
            Car(PlayerIdx, f2: 50),
            Car(1, f2: 10),
            Car(2, f2: 25),
            Car(3, f2: 52),
            Car(4, f2: 90));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.Equal("2", result.Nearest.CarNumber);
        Assert.Equal("3", result.Second!.Value.CarNumber);
    }

    [Fact]
    public void NobodyAheadInClass_PricesTheCarBehindInstead()
    {
        // Leading the class, the question turns round: can they jump you by
        // stopping first? With a 30s lane and a 2s gap, plainly not.
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 52));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.True(result.HasProjection);
        Assert.Equal("1", result.Nearest.CarNumber);
        Assert.False(result.Nearest.IsAheadNow);
        Assert.Null(result.Second);
    }

    [Fact]
    public void OtherClasses_AreNotRivals()
    {
        // A GTP car's stop changes nothing about a GT3 driver's race.
        var classes = new Dictionary<int, string> { [1] = "GTP" };
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster(classesByCarIdx: classes), PitLoss);

        Assert.False(result.HasProjection);
    }

    [Fact]
    public void RivalAlreadyInTheLane_IsNotAStopToForecast()
    {
        // They are taking it. The gap is already moving at pit-lane speed, so
        // adding a whole lane cost on top would double-count it.
        var snapshot = Snapshot(
            Car(PlayerIdx, f2: 50),
            Car(1, f2: 25, onPitRoad: true),
            Car(2, f2: 40));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.Equal("2", result.Nearest.CarNumber);
    }

    [Fact]
    public void NoLearnedPitLoss_ProjectsNothing()
    {
        // Better silent than guessed: the whole answer is scaled by this number.
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster(), pitLossSeconds: null);

        Assert.False(result.HasProjection);
    }

    [Fact]
    public void NotARace_ProjectsNothing()
    {
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster("Open Qualify"), PitLoss);

        Assert.False(result.HasProjection);
    }

    [Fact]
    public void CarsWithNoClassifiedGap_AreIgnored()
    {
        var snapshot = Snapshot(
            Car(PlayerIdx, f2: 50),
            Car(1, f2: -1),
            Car(2, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.Equal("2", result.Nearest.CarNumber);
    }

    [Fact]
    public void PaceCarsAndSpectators_AreIgnored()
    {
        // Car 9 is in the world with a gap but absent from the roster.
        var snapshot = Snapshot(
            Car(PlayerIdx, f2: 50),
            Car(9, f2: 45),
            Car(1, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.Equal("1", result.Nearest.CarNumber);
    }

    [Fact]
    public void PlayerWithNoClassifiedGap_ProjectsNothing()
    {
        var snapshot = Snapshot(Car(PlayerIdx, f2: -1), Car(1, f2: 25));

        var result = RivalStopProjector.Compute(snapshot, Roster(), PitLoss);

        Assert.False(result.HasProjection);
    }

    [Fact]
    public void AloneInClass_ProjectsNothing()
    {
        var classes = new Dictionary<int, string> { [1] = "GTP", [2] = "GTP" };
        var snapshot = Snapshot(Car(PlayerIdx, f2: 50), Car(1, f2: 25), Car(2, f2: 60));

        var result = RivalStopProjector.Compute(snapshot, Roster(classesByCarIdx: classes), PitLoss);

        Assert.False(result.HasProjection);
    }

    private static CarTelemetry Car(int carIdx, double f2, bool onPitRoad = false) =>
        new(
            CarIdx: carIdx,
            Lap: 1,
            LapDistPct: 0.5f,
            EstTimeSeconds: 45,
            OnPitRoad: onPitRoad,
            Surface: CarTrackSurface.OnTrack,
            Position: carIdx + 1,
            ClassPosition: carIdx + 1,
            LapsCompleted: 1,
            BestLapTimeSeconds: 90,
            LastLapTimeSeconds: 91,
            F2TimeSeconds: (float)f2);

    private static SessionMetadata Roster(
        string sessionType = "Race",
        IReadOnlyDictionary<int, string>? classesByCarIdx = null)
    {
        var drivers = new Dictionary<int, RosterDriver>();
        foreach (var carIdx in new[] { PlayerIdx, 1, 2, 3, 4 })
        {
            var className = classesByCarIdx is not null && classesByCarIdx.TryGetValue(carIdx, out var c)
                ? c
                : "GT3";

            drivers[carIdx] = new RosterDriver(
                CarIdx: carIdx,
                DisplayName: $"Driver {carIdx}",
                CarNumber: carIdx.ToString(),
                IRating: 2000,
                License: "A 3.5",
                ClassEstLapTimeSeconds: 90,
                ClassShortName: className,
                ClassColorRaw: "ff9933");
        }

        return new SessionMetadata(
            DriversByCarIdx: drivers,
            SessionTypesByNum: new Dictionary<int, string> { [1] = sessionType },
            PlayerSetupName: "baseline",
            PlayerSetupIsModified: false,
            TrackLengthMeters: 5000);
    }

    private static TelemetrySnapshot Snapshot(params CarTelemetry[] cars) =>
        new()
        {
            SessionTimeSeconds = 600,
            SessionNum = 1,
            SessionTimeRemainSeconds = 1800,
            SessionLapsRemain = 20,
            Lap = 5,
            FuelLevelLiters = 40,
            SpeedMetersPerSecond = 50,
            Gear = 4,
            IsOnTrack = true,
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
