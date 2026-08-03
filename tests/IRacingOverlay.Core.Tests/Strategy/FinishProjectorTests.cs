using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Strategy;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Tests.Strategy;

public class FinishProjectorTests
{
    private const int PlayerIdx = 0;
    private const double LapSeconds = 90;

    /// <summary>Frames per second of staged telemetry - enough to fill the window
    /// past its minimum sample count and span.</summary>
    private const double FrameSeconds = 1.0;

    [Fact]
    public void RivalClosingFastEnough_TakesThePositionByTheFlag()
    {
        // The player is 2s ahead of the car behind, which is taking 1s a lap back.
        // Six laps left, so it arrives well before the flag: P1 becomes P2.
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap: [(1, start: 2.0, rate: -1.0)]);

        var projection = projector.Projection;

        Assert.True(projection.HasProjection);
        Assert.Equal(1, projection.CurrentClassPosition);
        Assert.Equal(2, projection.ClassPosition);
        Assert.Equal(-1, projection.PositionsGained);
        Assert.Equal(6, projection.LapsRemaining);
        Assert.Equal(1, projection.RatedRivals);
    }

    [Fact]
    public void RivalClosingTooSlowlyToArrive_ChangesNothing()
    {
        // Same 2s gap, but only a tenth a lap: six laps takes back 0.6s, and the
        // position holds. The forecast that says "stop defending" is as useful as
        // the one that says "push".
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap: [(1, start: 2.0, rate: -0.1)]);

        var projection = projector.Projection;

        Assert.True(projection.HasProjection);
        Assert.Equal(1, projection.ClassPosition);
        Assert.Equal(0, projection.PositionsGained);
    }

    [Fact]
    public void CatchingTheCarAhead_GainsThePosition()
    {
        // Two seconds behind the car ahead and taking half a second a lap out of
        // it: six laps is three seconds, so the pass lands before the flag.
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap: [(1, start: -2.0, rate: 0.5)]);

        var projection = projector.Projection;

        Assert.Equal(2, projection.CurrentClassPosition);
        Assert.Equal(1, projection.ClassPosition);
        Assert.Equal(1, projection.PositionsGained);
    }

    [Fact]
    public void EveryRivalIsProjected_NotOnlyTheNearest()
    {
        // Aggregating is the whole point: one car arriving and one escaping are two
        // changes to the same finishing position.
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap:
        [
            (1, start: -2.0, rate: 0.5),   // caught before the flag
            (2, start: -20.0, rate: 0.1),  // stays ahead
            (3, start: 1.5, rate: -1.0),   // arrives from behind
        ]);

        var projection = projector.Projection;

        Assert.Equal(3, projection.CurrentClassPosition);
        Assert.Equal(3, projection.ClassPosition);
        Assert.Equal(0, projection.PositionsGained);
        Assert.Equal(3, projection.RatedRivals);
    }

    [Fact]
    public void OtherClassesAreNotCounted()
    {
        // A GTP car ahead is not a place in the player's race.
        var projector = new FinishProjector();
        var classes = new Dictionary<int, string> { [1] = "GTP" };
        Run(projector, laps: 6, gapPerLap: [(1, start: -2.0, rate: 0.5)], classes: classes);

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void FlagTooFarOut_ProjectsNothing()
    {
        // A minute of gaps cannot vouch for a race that still has thirty laps of
        // tyres, fuel and traffic in it.
        var projector = new FinishProjector();
        Run(projector, laps: 30, gapPerLap: [(1, start: 2.0, rate: -1.0)]);

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void NotARace_ProjectsNothing()
    {
        // F2Time carries a best lap time outside a race, not a gap to the leader.
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap: [(1, start: 2.0, rate: -1.0)], sessionType: "Open Qualify");

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void TooFewFramesToRateAnyone_ProjectsNothing()
    {
        // Two frames is not a rate, and "at the flag" would just be "where you are"
        // dressed up as a forecast.
        var projector = new FinishProjector();

        projector.Update(Snapshot(0, 6, Car(PlayerIdx, 20), Car(1, 22)), Roster());
        projector.Update(Snapshot(1, 6, Car(PlayerIdx, 20), Car(1, 21.9)), Roster());

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void PitStopSizedJumpInTheGap_StartsTheHistoryAgain()
    {
        // A rival stopping moves the gap by half a minute in one frame. Regressing
        // across that would report a closing rate nobody drove.
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap: [(1, start: 2.0, rate: -1.0)]);
        Assert.True(projector.Projection.HasProjection);

        projector.Update(Snapshot(61, 6, Car(PlayerIdx, 20), Car(1, 22 + 30)), Roster());

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void SessionChange_ForgetsEverything()
    {
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap: [(1, start: 2.0, rate: -1.0)]);
        Assert.True(projector.Projection.HasProjection);

        var next = Snapshot(0, 6, Car(PlayerIdx, 20), Car(1, 22)) with { SessionNum = 2 };
        projector.Update(next, Roster());

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void PlayerWithNoClassifiedGap_ProjectsNothing()
    {
        var projector = new FinishProjector();
        projector.Update(Snapshot(0, 6, Car(PlayerIdx, -1), Car(1, 22)), Roster());

        Assert.False(projector.Projection.HasProjection);
    }

    [Fact]
    public void PaceCarsAndSpectators_AreIgnored()
    {
        // Car 9 is in the world with a gap but absent from the roster, so it can't
        // hand or take a position - only the one real rival counts.
        var projector = new FinishProjector();
        Run(projector, laps: 6, gapPerLap:
        [
            (1, start: -2.0, rate: 0.0),
            (9, start: -5.0, rate: 0.0),
        ]);

        var projection = projector.Projection;

        Assert.Equal(2, projection.CurrentClassPosition);
        Assert.Equal(2, projection.ClassPosition);
        Assert.Equal(1, projection.RatedRivals);
    }

    /// <summary>
    /// Feeds a minute of frames where each named rival's gap to the player moves at
    /// a fixed rate. The player's own F2Time is held still, so a rival's F2Time
    /// carries the whole of the gap.
    /// </summary>
    private static void Run(
        FinishProjector projector,
        int laps,
        (int carIdx, double start, double rate)[] gapPerLap,
        IReadOnlyDictionary<int, string>? classes = null,
        string sessionType = "Race")
    {
        const double playerF2 = 20;
        var roster = Roster(sessionType, classes);

        for (var frame = 0; frame <= 60; frame++)
        {
            var time = frame * FrameSeconds;
            var cars = new CarTelemetry[gapPerLap.Length + 1];
            cars[0] = Car(PlayerIdx, playerF2);

            for (var i = 0; i < gapPerLap.Length; i++)
            {
                var (carIdx, start, rate) = gapPerLap[i];
                var gap = start + rate * (time / LapSeconds);
                cars[i + 1] = Car(carIdx, playerF2 + gap);
            }

            projector.Update(Snapshot(time, laps, cars), roster);
        }
    }

    private static CarTelemetry Car(int carIdx, double f2) =>
        new(
            CarIdx: carIdx,
            Lap: 1,
            LapDistPct: 0.5f,
            EstTimeSeconds: 45,
            OnPitRoad: false,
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
                ClassEstLapTimeSeconds: (float)LapSeconds,
                ClassShortName: className,
                ClassColorRaw: "ff9933");
        }

        return new SessionMetadata(
            DriversByCarIdx: drivers,
            SessionTypesByNum: new Dictionary<int, string> { [1] = sessionType, [2] = sessionType },
            PlayerSetupName: "baseline",
            PlayerSetupIsModified: false,
            TrackLengthMeters: 5000);
    }

    private static TelemetrySnapshot Snapshot(double time, int lapsRemaining, params CarTelemetry[] cars) =>
        new()
        {
            SessionTimeSeconds = time,
            SessionNum = 1,
            SessionTimeRemainSeconds = (float)(lapsRemaining * LapSeconds),
            SessionLapsRemain = lapsRemaining,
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
