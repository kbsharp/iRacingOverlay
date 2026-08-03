using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Formatting;

public class RivalStopFormatTests
{
    [Fact]
    public void RivalDroppingBehind_ReadsAsASentenceWithTheCarInTheQuestion()
    {
        var projection = new RivalStopProjection(
            Nearest: new RivalStop("63", GapNowSeconds: -25, GapAfterStopSeconds: 4.1),
            Second: null,
            PitLossSeconds: 29);

        Assert.Equal("IF #63 PITS NOW", RivalStopFormat.Question(projection));
        Assert.Equal("4.1s behind you", RivalStopFormat.Outcome(projection));
        Assert.Equal("costs them 29s", RivalStopFormat.Working(projection));
    }

    [Fact]
    public void RivalStayingAhead_SaysWhichSideOfYouTheyLand()
    {
        // The version that says stop covering them - and the sign is the whole
        // reading, so it is spelled out rather than left on a minus.
        var projection = new RivalStopProjection(
            Nearest: new RivalStop("63", GapNowSeconds: -40, GapAfterStopSeconds: -11),
            Second: null,
            PitLossSeconds: 29);

        Assert.Equal("11s ahead of you", RivalStopFormat.Outcome(projection));
    }

    [Fact]
    public void SecondRival_SharesTheWorkingLineWithTheLaneCost()
    {
        var projection = new RivalStopProjection(
            Nearest: new RivalStop("63", GapNowSeconds: -25, GapAfterStopSeconds: 4.1),
            Second: new RivalStop("12", GapNowSeconds: 5, GapAfterStopSeconds: 34),
            PitLossSeconds: 29);

        // "you" is spelled out once, on the headline. Repeating it here only cost
        // the line its last few characters to trimming.
        Assert.Equal(
            "#12 rejoins 34s behind · costs them 29s",
            RivalStopFormat.Working(projection));
    }

    [Fact]
    public void GapsKeepATenthUnderTenSecondsAndWholeSecondsAbove()
    {
        // The figure is built on a pit loss quoted in whole seconds, so tenths
        // beyond ten would claim a precision it doesn't have.
        var near = new RivalStopProjection(
            new RivalStop("63", -25, 9.94), null, 29);
        var far = new RivalStopProjection(
            new RivalStop("63", -25, 34.4), null, 29);

        Assert.Equal("9.9s behind you", RivalStopFormat.Outcome(near));
        Assert.Equal("34s behind you", RivalStopFormat.Outcome(far));
    }

    [Fact]
    public void NoProjection_ShowsThePlaceholderAndNothingElse()
    {
        Assert.Equal(string.Empty, RivalStopFormat.Question(RivalStopProjection.None));
        Assert.Equal(TelemetryFormat.Placeholder, RivalStopFormat.Outcome(RivalStopProjection.None));
        Assert.Equal(string.Empty, RivalStopFormat.Working(RivalStopProjection.None));
    }
}
