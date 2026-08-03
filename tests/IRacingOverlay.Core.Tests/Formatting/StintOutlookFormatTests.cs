using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Formatting;

public class StintOutlookFormatTests
{
    [Fact]
    public void LosingTime_ReadsSignedWithItsHorizonAndWorking()
    {
        var outlook = new StintOutlook(
            new StintPace(SecondsLostPerLap: 0.14, LapsFitted: 8, StintLap: 12),
            WorthwhileLaps: 19,
            PitLossSeconds: 29);

        Assert.Equal("+0.14s/lap", StintOutlookFormat.Trend(outlook));
        Assert.Equal("worth ~19 laps", StintOutlookFormat.Worth(outlook));
        Assert.Equal("lap 12 · 8 laps fitted · vs 29s to pit", StintOutlookFormat.Working(outlook));
    }

    [Fact]
    public void GainingTime_KeepsItsSignAndDropsTheHorizon()
    {
        // The sign is the reading: the same 0.04 is opposite advice either way.
        var outlook = new StintOutlook(
            new StintPace(SecondsLostPerLap: -0.04, LapsFitted: 9, StintLap: 9),
            WorthwhileLaps: null,
            PitLossSeconds: 29);

        Assert.Equal("-0.04s/lap", StintOutlookFormat.Trend(outlook));
        Assert.Equal(string.Empty, StintOutlookFormat.Worth(outlook));
    }

    [Fact]
    public void WithoutAHorizon_TheWorkingDropsThePitLossItDidntSpend()
    {
        var outlook = new StintOutlook(
            new StintPace(SecondsLostPerLap: 0.14, LapsFitted: 7, StintLap: 7),
            WorthwhileLaps: null,
            PitLossSeconds: null);

        Assert.Equal("lap 7 · 7 laps fitted", StintOutlookFormat.Working(outlook));
    }

    [Fact]
    public void NoOutlook_ShowsThePlaceholderAndNothingElse()
    {
        Assert.Equal(TelemetryFormat.Placeholder, StintOutlookFormat.Trend(StintOutlook.None));
        Assert.Equal(string.Empty, StintOutlookFormat.Worth(StintOutlook.None));
        Assert.Equal(string.Empty, StintOutlookFormat.Working(StintOutlook.None));
    }
}
