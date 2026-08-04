using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Strategy;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Tests.Strategy;

public class CautionStopPricerTests
{
    private const SessionFlags Caution = SessionFlags.Yellow | SessionFlags.Caution;

    [Fact]
    public void UnderCaution_WithBothFiguresLearned_PricesTheStopAndTheSaving()
    {
        var stop = CautionStopPricer.Compute(Caution, 11, cautionSampleCount: 5, greenLossSeconds: 29);

        Assert.True(stop.HasPrice);
        Assert.Equal(11, stop.LossSeconds);
        Assert.Equal(18, stop.SavingSeconds);
        Assert.Equal("11s", CautionStopFormat.Cost(stop));
        Assert.Equal("saves 18s", CautionStopFormat.Saving(stop));
        Assert.Equal("vs 29s green · 5 caution stops", CautionStopFormat.Working(stop));
    }

    [Fact]
    public void UnderGreen_ThereIsNoDecisionToPrice()
    {
        // The figure is perfectly well known here; it just isn't a call. A caution
        // price showing under green would be a number waiting for a use.
        var stop = CautionStopPricer.Compute(SessionFlags.Green, 11, 5, 29);

        Assert.False(stop.HasPrice);
        Assert.Equal(CautionStop.None, stop);
    }

    [Theory]
    [InlineData(SessionFlags.Yellow)]
    [InlineData(SessionFlags.YellowWaving)]
    public void LocalYellow_IsNotACaution(SessionFlags flags)
    {
        // A sector yellow leaves the rest of the field at racing speed - stopping
        // under one costs exactly what stopping normally costs.
        Assert.False(CautionStopPricer.Compute(flags, 11, 5, 29).HasPrice);
    }

    [Fact]
    public void CautionOut_ButNothingMeasuredUnderOneYet_SaysNothing()
    {
        // The first caution of a race, before the lane has filled. Pricing it off
        // the green figure would say a yellow stop costs about twice what it does.
        var stop = CautionStopPricer.Compute(Caution, null, cautionSampleCount: 0, greenLossSeconds: 29);

        Assert.False(stop.HasPrice);
        Assert.Equal(string.Empty, CautionStopFormat.Working(stop));
    }

    [Fact]
    public void GreenCostNotLearnedYet_StillPricesTheStopWithoutTheComparison()
    {
        // A race that went yellow before anyone had stopped under green. The cost
        // is still measured and still a decision; only the "saves" half is missing.
        var stop = CautionStopPricer.Compute(Caution, 12, cautionSampleCount: 3, greenLossSeconds: null);

        Assert.True(stop.HasPrice);
        Assert.Null(stop.SavingSeconds);
        Assert.Equal("12s", CautionStopFormat.Cost(stop));
        Assert.Equal(string.Empty, CautionStopFormat.Saving(stop));
        Assert.Equal("3 caution stops", CautionStopFormat.Working(stop));
    }

    [Fact]
    public void CautionStopThatIsNotActuallyCheaper_NamesNoSaving()
    {
        // A tight field can make the two figures meet. "saves -2s" is a number to
        // decode; the cost above already says everything there is to say.
        var stop = CautionStopPricer.Compute(Caution, 31, cautionSampleCount: 4, greenLossSeconds: 29);

        Assert.True(stop.HasPrice);
        Assert.Null(stop.SavingSeconds);
        Assert.Equal(string.Empty, CautionStopFormat.Saving(stop));
        Assert.Equal("vs 29s green · 4 caution stops", CautionStopFormat.Working(stop));
    }

    [Fact]
    public void SingleSample_IsCountedInTheSingular()
    {
        var stop = CautionStopPricer.Compute(Caution, 11, cautionSampleCount: 1, greenLossSeconds: null);

        Assert.Equal("1 caution stop", CautionStopFormat.Working(stop));
    }

    [Fact]
    public void NoPrice_ShowsAPlaceholderRatherThanAZero()
    {
        Assert.Equal(TelemetryFormat.Placeholder, CautionStopFormat.Cost(CautionStop.None));
    }
}
