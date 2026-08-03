using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Strategy;

public class StintOutlookPlannerTests
{
    [Fact]
    public void LosingTime_NamesTheLapTheStintHasCostAStop()
    {
        // 0.3 s/lap against a 29 s stop: by lap n the stint has given away
        // 0.3·n(n-1)/2, which reaches 29 s at n ≈ 14.4 - so 14 laps still sit under
        // the cost of stopping and 15 do not.
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: 0.3, stintLap: 12), pitLossSeconds: 29);

        Assert.True(outlook.HasOutlook);
        Assert.Equal(14, outlook.WorthwhileLaps);
        Assert.Equal(29, outlook.PitLossSeconds);

        var laps = outlook.WorthwhileLaps!.Value;
        Assert.True(0.3 * laps * (laps - 1) / 2 <= 29);
        Assert.True(0.3 * (laps + 1) * laps / 2 > 29);
    }

    [Fact]
    public void GainingTime_HasNoHorizonToName()
    {
        // Nothing is being given up, so there is no lap at which it adds up to a
        // stop. The trend still shows; the horizon doesn't.
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: -0.08, stintLap: 12), pitLossSeconds: 29);

        Assert.True(outlook.HasOutlook);
        Assert.Null(outlook.WorthwhileLaps);
    }

    [Fact]
    public void NoLearnedPitLoss_ShowsTheTrendWithoutAHorizon()
    {
        // Same shape as the push-or-save strip: it prices what it can measure and
        // stays silent about what it can't.
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: 0.3, stintLap: 12), pitLossSeconds: null);

        Assert.True(outlook.HasOutlook);
        Assert.Null(outlook.WorthwhileLaps);
        Assert.Null(outlook.PitLossSeconds);
    }

    [Fact]
    public void ZeroPitLoss_IsTreatedAsUnknown()
    {
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: 0.3, stintLap: 12), pitLossSeconds: 0);

        Assert.Null(outlook.WorthwhileLaps);
        Assert.Null(outlook.PitLossSeconds);
    }

    [Fact]
    public void HorizonFurtherOutThanTheLapsDriven_IsNotRead()
    {
        // A gentle trend puts the crossing point 34 laps out. After five laps of a
        // stint that is a claim about laps nobody has driven, so it isn't made.
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: 0.05, stintLap: 5), pitLossSeconds: 29);

        Assert.True(outlook.HasOutlook);
        Assert.Null(outlook.WorthwhileLaps);
    }

    [Fact]
    public void HorizonInsideOneObservedStintFurther_IsRead()
    {
        // The same trend, twenty laps in: the answer is now within one whole
        // observed stint of the laps actually driven, which is the same
        // extrapolation limit the save-cost fit uses.
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: 0.05, stintLap: 20), pitLossSeconds: 29);

        Assert.Equal(34, outlook.WorthwhileLaps);
    }

    [Fact]
    public void HorizonAlreadyPassed_IsStillNamed()
    {
        // The most actionable case there is: the stint has been out longer than it
        // was worth, and saying so is the whole point.
        var outlook = StintOutlookPlanner.Compute(
            Pace(secondsLost: 0.5, stintLap: 18), pitLossSeconds: 29);

        Assert.Equal(11, outlook.WorthwhileLaps);
        Assert.True(outlook.WorthwhileLaps < outlook.Pace.StintLap);
    }

    [Fact]
    public void NoPaceYet_HasNoOutlook()
    {
        var outlook = StintOutlookPlanner.Compute(StintPace.None, pitLossSeconds: 29);

        Assert.False(outlook.HasOutlook);
        Assert.Null(outlook.WorthwhileLaps);
    }

    private static StintPace Pace(double secondsLost, int stintLap) =>
        new(secondsLost, LapsFitted: 8, StintLap: stintLap);
}
