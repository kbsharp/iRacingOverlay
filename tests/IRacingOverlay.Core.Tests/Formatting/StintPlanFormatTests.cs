using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Settings;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Formatting;

public class StintPlanFormatTests
{
    [Fact]
    public void ThreeStops_AllFitAndNothingIsHidden()
    {
        var plan = Plan((18, 62), (37, 62), (54, 41));

        Assert.Equal("L18 · 62L   L37 · 62L   L54 · 41L", StintPlanFormat.Stops(plan, FuelUnit.Liters));
        Assert.Equal(string.Empty, StintPlanFormat.More(plan));
    }

    [Fact]
    public void MoreThanThree_DrawsTwoAndCountsTheRest()
    {
        // The overflow note has to share the line, so it takes an entry's place
        // rather than squeezing all three.
        var plan = Plan((18, 62), (37, 62), (54, 62), (71, 62), (88, 41));

        Assert.Equal("L18 · 62L   L37 · 62L", StintPlanFormat.Stops(plan, FuelUnit.Liters));
        Assert.Equal("+3 more", StintPlanFormat.More(plan));
    }

    [Fact]
    public void Gallons_ConvertsAndKeepsTheUnitOnEveryStop()
    {
        // 62 L is 16.4 gal, 41 L is 10.8 - whole units either way, so the strip
        // doesn't change width with the setting.
        var plan = Plan((18, 62), (37, 41));

        Assert.Equal("L18 · 16gal   L37 · 11gal", StintPlanFormat.Stops(plan, FuelUnit.Gallons));
    }

    [Fact]
    public void NoPlan_ShowsThePlaceholderAndNoOverflow()
    {
        Assert.Equal(TelemetryFormat.Placeholder, StintPlanFormat.Stops(StintPlan.None, FuelUnit.Liters));
        Assert.Equal(string.Empty, StintPlanFormat.More(StintPlan.None));
    }

    [Fact]
    public void SingleStop_IsNotAPlanAndDrawsNothing()
    {
        var plan = Plan((18, 41));

        Assert.Equal(TelemetryFormat.Placeholder, StintPlanFormat.Stops(plan, FuelUnit.Liters));
    }

    private static StintPlan Plan(params (int Lap, double Liters)[] stops) =>
        new(stops
            .Select((stop, i) => new PlannedStop(stop.Lap, stop.Liters, i == stops.Length - 1))
            .ToList());
}
