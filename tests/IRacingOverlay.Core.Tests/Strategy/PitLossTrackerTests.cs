using IRacingOverlay.Core.Strategy;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Tests.Strategy;

public class PitLossTrackerTests
{
    [Fact]
    public void NoStopsSeen_IsNotLearned()
    {
        var tracker = new PitLossTracker();

        tracker.Update(Snapshot(OnTrack(1, f2: 10)));

        Assert.False(tracker.IsLearned);
        Assert.Null(tracker.MedianLossSeconds);
        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void OneStop_IsRecordedButNotYetTrusted()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 10, exitF2: 40);

        Assert.Equal(1, tracker.SampleCount);

        // One stop can be anyone's bad day - a queue, a slow release, damage.
        Assert.False(tracker.IsLearned);
        Assert.Null(tracker.MedianLossSeconds);
    }

    [Fact]
    public void ThreeStops_LearnsTheMedianLoss()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 10, exitF2: 38); // 28
        Stop(tracker, carIdx: 2, entryF2: 20, exitF2: 50); // 30
        Stop(tracker, carIdx: 3, entryF2: 5, exitF2: 34);  // 29

        Assert.True(tracker.IsLearned);
        Assert.Equal(29, tracker.MedianLossSeconds);
    }

    [Fact]
    public void ThreeStops_AlsoLearnsTheQuickestOne()
    {
        // The splash-and-dash stand-in: a stop that only takes a few litres is the
        // shortest kind there is, and the shortest one the field has made is the
        // only measurement of that the sim can give.
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 10, exitF2: 38); // 28
        Stop(tracker, carIdx: 2, entryF2: 20, exitF2: 50); // 30
        Stop(tracker, carIdx: 3, entryF2: 5, exitF2: 29);  // 24

        Assert.Equal(24, tracker.FastestLossSeconds);
        Assert.Equal(28, tracker.MedianLossSeconds);
    }

    [Fact]
    public void QuickestStop_WaitsForTheSameThreeSamplesTheMedianDoes()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 10, exitF2: 34); // 24
        Stop(tracker, carIdx: 2, entryF2: 20, exitF2: 50); // 30

        Assert.Null(tracker.FastestLossSeconds);
    }

    [Fact]
    public void EvenSampleCount_AveragesTheMiddlePair()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 20); // 20
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 30); // 30
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 40); // 40
        Stop(tracker, carIdx: 4, entryF2: 0, exitF2: 50); // 50

        Assert.Equal(35, tracker.MedianLossSeconds);
    }

    [Fact]
    public void MedianIgnoresOneRuinedStop()
    {
        // The whole reason for a median rather than a mean: a single stop that
        // went wrong must not move the figure the driver acts on.
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 28);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 29);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 110); // stuck behind another car

        Assert.Equal(29, tracker.MedianLossSeconds);
    }

    [Theory]
    [InlineData(2)]    // a drive-through, or a car that clipped the lane
    [InlineData(200)]  // damage repair, or sat out a session in the box
    public void ImplausibleStops_AreNotLearnedFrom(double lossSeconds)
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 10, exitF2: 10 + lossSeconds);

        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void OnlyTheEntryValueIsUsed_NotF2WhileStillInTheLane()
    {
        // F2Time keeps climbing all the while the car is stationary. If a later
        // in-lane frame overwrote the entry value the measured loss would collapse
        // toward zero - the stop would look free.
        var tracker = new PitLossTracker();

        tracker.Update(Snapshot(OnTrack(1, f2: 10)));
        tracker.Update(Snapshot(InLane(1, f2: 12)));
        tracker.Update(Snapshot(InLane(1, f2: 25)));
        tracker.Update(Snapshot(InLane(1, f2: 38)));
        tracker.Update(Snapshot(OnTrack(1, f2: 40)));

        Assert.Equal(1, tracker.SampleCount);

        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 30);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 30);

        Assert.Equal(30, tracker.MedianLossSeconds);
    }

    [Fact]
    public void CarAlreadyInTheLaneAtFirstSight_IsNotMeasured()
    {
        // We never saw it enter, so there is no "before" - measuring from the
        // first in-lane frame would report a fraction of the real loss.
        var tracker = new PitLossTracker();

        tracker.Update(Snapshot(InLane(1, f2: 30)));
        tracker.Update(Snapshot(OnTrack(1, f2: 40)));

        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void CarLeavingTheWorld_IsNotMistakenForLeavingTheLane()
    {
        // A disconnect mid-stop must not bank a half-measured stop.
        var tracker = new PitLossTracker();

        tracker.Update(Snapshot(OnTrack(1, f2: 10)));
        tracker.Update(Snapshot(InLane(1, f2: 12)));
        tracker.Update(Snapshot(Car(1, f2: 30, surface: CarTrackSurface.NotInWorld, onPitRoad: false)));

        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void SessionChange_ForgetsEverything()
    {
        // A practice lane and a race lane are not the same measurement.
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 28);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 29);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 30);
        Assert.True(tracker.IsLearned);

        tracker.Update(Snapshot(sessionNum: 2, flags: SessionFlags.Green, cars: OnTrack(1, f2: 10)));

        Assert.False(tracker.IsLearned);
        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void OnlyTheRecentPastIsKept()
    {
        // The lane gets slower in the wet and quicker as a race dries out; a
        // stop from an hour ago should not still be voting.
        var tracker = new PitLossTracker();

        for (var i = 0; i < 12; i++)
        {
            Stop(tracker, carIdx: i, entryF2: 0, exitF2: 20);
        }

        Assert.Equal(20, tracker.MedianLossSeconds);

        for (var i = 0; i < 12; i++)
        {
            Stop(tracker, carIdx: 100 + i, entryF2: 0, exitF2: 40);
        }

        Assert.Equal(12, tracker.SampleCount);
        Assert.Equal(40, tracker.MedianLossSeconds);
    }

    // ---- Caution bucket ----------------------------------------------------

    [Fact]
    public void StopsUnderCaution_AreLearnedSeparatelyFromGreenOnes()
    {
        // The whole point of the split: with the field gathered up behind a pace
        // car the same trip down the lane drops you past far less road, so one
        // median over both would be wrong in both directions.
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 28);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 29);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 30);

        Stop(tracker, carIdx: 4, entryF2: 0, exitF2: 10, Caution);
        Stop(tracker, carIdx: 5, entryF2: 0, exitF2: 11, Caution);
        Stop(tracker, carIdx: 6, entryF2: 0, exitF2: 12, Caution);

        Assert.Equal(29, tracker.MedianLossSeconds);
        Assert.Equal(3, tracker.SampleCount);

        Assert.Equal(11, tracker.CautionMedianLossSeconds);
        Assert.Equal(3, tracker.CautionSampleCount);
    }

    [Fact]
    public void CautionStops_DoNotPolluteTheGreenFigure()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 29, Caution);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 29, Caution);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 29, Caution);

        Assert.False(tracker.IsLearned);
        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void CautionBucket_WaitsForTheSameThreeSamples()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 10, Caution);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 12, Caution);

        Assert.Equal(2, tracker.CautionSampleCount);
        Assert.False(tracker.IsCautionLearned);
        Assert.Null(tracker.CautionMedianLossSeconds);
    }

    [Fact]
    public void CheapCautionStops_AreKeptRatherThanFilteredAsDriveThroughs()
    {
        // The green floor throws out anything under five seconds as a car that
        // never really stopped. Under a caution a three-second stop is the whole
        // point of the feature, so the filter there is having stood in the box.
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 3, Caution);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 4, Caution);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 2, Caution);

        Assert.Equal(3, tracker.CautionMedianLossSeconds);
    }

    [Fact]
    public void CarThatOnlyDrivesThroughTheLaneUnderCaution_IsNotAStop()
    {
        // No time floor is available to catch this one, so the box is what tells a
        // service stop from a car cutting through - and the sim publishes it.
        var tracker = new PitLossTracker();

        for (var carIdx = 1; carIdx <= 3; carIdx++)
        {
            tracker.Update(Snapshot(Caution, OnTrack(carIdx, 0)));
            tracker.Update(Snapshot(Caution, OnPitRoad(carIdx, 0)));
            tracker.Update(Snapshot(Caution, OnTrack(carIdx, 4)));
        }

        Assert.Equal(0, tracker.CautionSampleCount);
    }

    [Fact]
    public void StopMeasuredAcrossAFlagChange_IsDiscarded()
    {
        // A caution thrown mid-stop compresses the whole field toward the car; a
        // restart while it is in the box spreads the field back out. Either way the
        // two ends of the measurement are taken against fields of different shapes.
        var tracker = new PitLossTracker();

        tracker.Update(Snapshot(OnTrack(1, f2: 10)));
        tracker.Update(Snapshot(InLane(1, f2: 10)));
        tracker.Update(Snapshot(Caution, InLane(1, f2: 20)));
        tracker.Update(Snapshot(Caution, OnTrack(1, f2: 40)));

        Assert.Equal(0, tracker.SampleCount);
        Assert.Equal(0, tracker.CautionSampleCount);
    }

    [Fact]
    public void LocalYellow_IsNotAFullCourseCaution()
    {
        // A sector yellow leaves the rest of the field at racing speed, so stopping
        // under one costs what stopping normally costs. Only the caution bits mean
        // the field has been gathered up.
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 28, SessionFlags.Yellow);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 29, SessionFlags.YellowWaving);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 30, SessionFlags.Yellow);

        Assert.Equal(29, tracker.MedianLossSeconds);
        Assert.Equal(0, tracker.CautionSampleCount);
    }

    [Fact]
    public void SessionChange_ForgetsTheCautionBucketToo()
    {
        var tracker = new PitLossTracker();

        Stop(tracker, carIdx: 1, entryF2: 0, exitF2: 10, Caution);
        Stop(tracker, carIdx: 2, entryF2: 0, exitF2: 11, Caution);
        Stop(tracker, carIdx: 3, entryF2: 0, exitF2: 12, Caution);
        Assert.True(tracker.IsCautionLearned);

        tracker.Update(Snapshot(sessionNum: 2, flags: SessionFlags.Green, cars: OnTrack(1, f2: 10)));

        Assert.False(tracker.IsCautionLearned);
        Assert.Equal(0, tracker.CautionSampleCount);
    }

    private const SessionFlags Caution = SessionFlags.Yellow | SessionFlags.Caution;

    private static void Stop(
        PitLossTracker tracker,
        int carIdx,
        double entryF2,
        double exitF2,
        SessionFlags flags = SessionFlags.Green)
    {
        tracker.Update(Snapshot(flags, OnTrack(carIdx, entryF2)));
        tracker.Update(Snapshot(flags, InLane(carIdx, entryF2)));
        tracker.Update(Snapshot(flags, OnTrack(carIdx, exitF2)));
    }

    private static CarTelemetry OnTrack(int carIdx, double f2) =>
        Car(carIdx, f2, CarTrackSurface.OnTrack, onPitRoad: false);

    private static CarTelemetry InLane(int carIdx, double f2) =>
        Car(carIdx, f2, CarTrackSurface.InPitStall, onPitRoad: true);

    /// <summary>On pit road but never in the box - a car cutting through the lane.</summary>
    private static CarTelemetry OnPitRoad(int carIdx, double f2) =>
        Car(carIdx, f2, CarTrackSurface.OnTrack, onPitRoad: true);

    private static CarTelemetry Car(
        int carIdx, double f2, CarTrackSurface surface, bool onPitRoad) =>
        new(
            CarIdx: carIdx,
            Lap: 1,
            LapDistPct: 0.5f,
            EstTimeSeconds: 0,
            OnPitRoad: onPitRoad,
            Surface: surface,
            Position: 1,
            ClassPosition: 1,
            LapsCompleted: 1,
            BestLapTimeSeconds: 90,
            LastLapTimeSeconds: 90,
            F2TimeSeconds: (float)f2);

    private static TelemetrySnapshot Snapshot(params CarTelemetry[] cars) =>
        Snapshot(sessionNum: 1, SessionFlags.Green, cars);

    private static TelemetrySnapshot Snapshot(SessionFlags flags, params CarTelemetry[] cars) =>
        Snapshot(sessionNum: 1, flags, cars);

    private static TelemetrySnapshot Snapshot(
        int sessionNum, SessionFlags flags, params CarTelemetry[] cars) =>
        new()
        {
            Flags = flags,
            SessionTimeSeconds = 0,
            SessionNum = sessionNum,
            SessionTimeRemainSeconds = 1800,
            SessionLapsRemain = 20,
            Lap = 1,
            FuelLevelLiters = 50,
            SpeedMetersPerSecond = 50,
            Gear = 4,
            IsOnTrack = true,
            PlayerCarIdx = 0,
            AirTempC = 20,
            TrackTempC = 30,
            Wetness = TrackWetness.Dry,
            BrakeBiasPct = 52,
            IncidentCount = 0,
            CarLeftRight = CarLeftRight.Clear,
            Cars = cars,
        };
}
