using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Formatting;

public class PitWindowFormatTests
{
    [Fact]
    public void WindowStillAhead_NamesTheLapsAndCountsDownToTheOpening()
    {
        var window = new PitWindow(
            OpensOnLap: 18,
            ClosesOnLap: 24,
            LapsUntilOpen: 3,
            LapsUntilClose: 9,
            IsOpen: false,
            OneFillReachesFinish: true);

        Assert.Equal("L18 – L24", PitWindowFormat.Laps(window));
        Assert.Equal("opens in 3", PitWindowFormat.Countdown(window));
    }

    [Fact]
    public void WindowOpen_CountsDownToTheClosingEdge()
    {
        // Same "3" as above and the opposite instruction, which is why the verb
        // carries the meaning rather than the number.
        var window = new PitWindow(
            OpensOnLap: 18,
            ClosesOnLap: 24,
            LapsUntilOpen: 0,
            LapsUntilClose: 3,
            IsOpen: true,
            OneFillReachesFinish: true);

        Assert.Equal("closes in 3", PitWindowFormat.Countdown(window));
    }

    [Fact]
    public void LastLapOfTheWindow_SaysSoRatherThanCountingZero()
    {
        var window = new PitWindow(
            OpensOnLap: 18,
            ClosesOnLap: 24,
            LapsUntilOpen: 0,
            LapsUntilClose: 0,
            IsOpen: true,
            OneFillReachesFinish: true);

        Assert.Equal("closes this lap", PitWindowFormat.Countdown(window));
    }

    [Fact]
    public void NoWindow_ShowsThePlaceholderAndNoCountdown()
    {
        Assert.Equal(TelemetryFormat.Placeholder, PitWindowFormat.Laps(PitWindow.None));
        Assert.Equal(string.Empty, PitWindowFormat.Countdown(PitWindow.None));
    }
}
