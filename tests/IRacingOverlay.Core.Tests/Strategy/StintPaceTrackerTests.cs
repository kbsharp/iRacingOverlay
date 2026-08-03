using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Strategy;

public class StintPaceTrackerTests
{
    private const int Session = 0;
    private const double BaseLapSeconds = 90;

    [Fact]
    public void StintGoingAway_ReportsTheRateItLosesAt()
    {
        // Eight laps, each a tenth slower than the last. The slope is the tenth.
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 8, perLapChange: 0.1);

        var pace = tracker.Pace;

        Assert.True(pace.IsKnown);
        Assert.Equal(0.1, pace.SecondsLostPerLap, 6);
        Assert.Equal(8, pace.LapsFitted);
        Assert.Equal(8, pace.StintLap);
    }

    [Fact]
    public void StintComingToTheDriver_ReportsANegativeRateRatherThanNothing()
    {
        // Tyres coming in and the tank emptying both make laps quicker, and that is
        // a real reading: it says don't stop yet. The sign is not forced.
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 8, perLapChange: -0.08);

        Assert.True(tracker.Pace.IsKnown);
        Assert.Equal(-0.08, tracker.Pace.SecondsLostPerLap, 6);
    }

    [Fact]
    public void FewerThanSixCleanLaps_SaysNothing()
    {
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 5, perLapChange: 0.1);

        Assert.False(tracker.Pace.IsKnown);
    }

    [Fact]
    public void FlatStint_SaysNothingRatherThanZero()
    {
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 10, perLapChange: 0.0);

        Assert.False(tracker.Pace.IsKnown);
    }

    [Fact]
    public void TrendTooSmallToMatter_SaysNothing()
    {
        // A hundredth a lap adds up to two tenths across a whole stint, which is
        // inside the scatter the outlier filter is already wading through. It is
        // reported as no reading rather than as a very small one.
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 10, perLapChange: 0.01);

        Assert.False(tracker.Pace.IsKnown);
    }

    [Fact]
    public void TrendJustOverTheFloor_IsReported()
    {
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 10, perLapChange: 0.04);

        Assert.True(tracker.Pace.IsKnown);
        Assert.Equal(0.04, tracker.Pace.SecondsLostPerLap, 6);
    }

    [Fact]
    public void SlowLapIsDroppedRatherThanCountedAsDegradation()
    {
        // A lap five seconds off - traffic, a mistake, a spin - late in a stint
        // would invent a degradation that isn't there. Seven clean laps plus one
        // ruined one must read the same as the seven.
        var clean = new StintPaceTracker();
        var withSpin = new StintPaceTracker();

        var time = 0.0;
        clean.Update(Session, 1, time, onPitRoad: false);
        withSpin.Update(Session, 1, time, onPitRoad: false);

        for (var i = 0; i < 7; i++)
        {
            time += BaseLapSeconds + i * 0.05;
            clean.Update(Session, 2 + i, time, onPitRoad: false);
            withSpin.Update(Session, 2 + i, time, onPitRoad: false);
        }

        // An eighth lap five seconds off the pace - well past the 5% cutoff.
        withSpin.Update(Session, 9, time + BaseLapSeconds + 5.0, onPitRoad: false);

        Assert.Equal(clean.Pace.SecondsLostPerLap, withSpin.Pace.SecondsLostPerLap, 6);
        Assert.Equal(7, withSpin.Pace.LapsFitted);
        Assert.Equal(8, withSpin.Pace.StintLap);
    }

    [Fact]
    public void PitStopEndsTheStint()
    {
        // The laps before a stop describe tyres that are no longer on the car.
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 8, perLapChange: 0.1);
        Assert.True(tracker.Pace.IsKnown);

        tracker.Update(Session, 9, 1000, onPitRoad: true);

        Assert.False(tracker.Pace.IsKnown);
        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void OutLapIsNotCountedInTheNewStint()
    {
        // Leaving the lane, the lap in progress touched pit road, so it is not the
        // new stint's first lap - the first clean one after it is.
        var tracker = new StintPaceTracker();

        var time = 0.0;
        tracker.Update(Session, 1, time, onPitRoad: true);
        time += BaseLapSeconds;
        tracker.Update(Session, 2, time, onPitRoad: false);

        for (var i = 0; i < 6; i++)
        {
            time += BaseLapSeconds;
            tracker.Update(Session, 3 + i, time, onPitRoad: false);
        }

        // Six clean laps banked, and the out-lap is not one of them.
        Assert.Equal(6, tracker.SampleCount);
    }

    [Fact]
    public void LapCounterGoingBackwards_EndsTheStint()
    {
        // A tow or a restart is as much a break as a stop is.
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 8, perLapChange: 0.1);

        tracker.Update(Session, 1, 2000, onPitRoad: false);

        Assert.Equal(0, tracker.SampleCount);
        Assert.False(tracker.Pace.IsKnown);
    }

    [Fact]
    public void SessionChange_ForgetsEverything()
    {
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 8, perLapChange: 0.1);

        tracker.Update(Session + 1, 1, 0, onPitRoad: false);

        Assert.Equal(0, tracker.SampleCount);
        Assert.False(tracker.Pace.IsKnown);
    }

    [Fact]
    public void SkippedLapIsNotRecorded()
    {
        // A lap counter that jumps two is a frame we missed, not a lap we timed.
        var tracker = new StintPaceTracker();

        var time = 0.0;
        tracker.Update(Session, 1, time, onPitRoad: false);
        time += BaseLapSeconds * 2;
        tracker.Update(Session, 3, time, onPitRoad: false);

        Assert.Equal(0, tracker.SampleCount);
    }

    [Fact]
    public void Reset_ForgetsTheStint()
    {
        var tracker = new StintPaceTracker();
        DriveStint(tracker, laps: 8, perLapChange: 0.1);

        tracker.Reset();

        Assert.Equal(0, tracker.SampleCount);
        Assert.False(tracker.Pace.IsKnown);
    }

    /// <summary>Drives a clean stint from a standing start, each lap
    /// <paramref name="perLapChange"/> seconds off the one before it.</summary>
    private static void DriveStint(StintPaceTracker tracker, int laps, double perLapChange)
    {
        var time = 0.0;
        tracker.Update(Session, 1, time, onPitRoad: false);

        for (var i = 0; i < laps; i++)
        {
            time += BaseLapSeconds + i * perLapChange;
            tracker.Update(Session, 2 + i, time, onPitRoad: false);
        }
    }
}
