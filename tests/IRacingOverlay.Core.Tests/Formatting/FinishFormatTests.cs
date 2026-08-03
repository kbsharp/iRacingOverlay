using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Formatting;

public class FinishFormatTests
{
    [Fact]
    public void GainingPlaces_ReadsAsAPositionAndAChangeFromHere()
    {
        var projection = new FinishProjection(
            ClassPosition: 8, CurrentClassPosition: 10, PositionsGained: 2,
            LapsRemaining: 6, RatedRivals: 4);

        Assert.Equal("P8", FinishFormat.Position(projection));
        Assert.Equal("▲2 from here", FinishFormat.Change(projection));
        Assert.Equal("over 6 laps at current pace", FinishFormat.Basis(projection));
    }

    [Fact]
    public void LosingPlaces_TurnsTheArrowRoundRatherThanSigningTheNumber()
    {
        var projection = new FinishProjection(
            ClassPosition: 11, CurrentClassPosition: 10, PositionsGained: -1,
            LapsRemaining: 4, RatedRivals: 3);

        Assert.Equal("▼1 from here", FinishFormat.Change(projection));
    }

    [Fact]
    public void HoldingStation_SaysSoRatherThanShowingAZeroArrow()
    {
        // "▲0 from here" would be a glyph carrying no information - the same
        // failure as a blank position-change column full of zeroes.
        var projection = new FinishProjection(
            ClassPosition: 8, CurrentClassPosition: 8, PositionsGained: 0,
            LapsRemaining: 3, RatedRivals: 2);

        Assert.Equal("holding P8", FinishFormat.Change(projection));
    }

    [Fact]
    public void LastLap_SaysLapRatherThanLaps()
    {
        var projection = new FinishProjection(
            ClassPosition: 8, CurrentClassPosition: 8, PositionsGained: 0,
            LapsRemaining: 1, RatedRivals: 2);

        Assert.Equal("over 1 lap at current pace", FinishFormat.Basis(projection));
    }

    [Fact]
    public void NoProjection_ShowsThePlaceholderAndNothingElse()
    {
        Assert.Equal(TelemetryFormat.Placeholder, FinishFormat.Position(FinishProjection.None));
        Assert.Equal(string.Empty, FinishFormat.Change(FinishProjection.None));
        Assert.Equal(string.Empty, FinishFormat.Basis(FinishProjection.None));
    }
}
