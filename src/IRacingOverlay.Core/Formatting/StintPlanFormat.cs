using System.Globalization;
using System.Text;
using IRacingOverlay.Core.Settings;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Formatting;

/// <summary>
/// Display strings for the stint plan.
///
/// Each stop reads as a lap and a fill - <c>L18 · 62L</c> - because those are the
/// two things a driver relays over the radio and the two things they can check
/// when the lap comes round. Litres are whole: a fill two stops away isn't known
/// to a hundredth, and printing one would dress a plan up as a measurement.
///
/// Only the next few are drawn. A twelve-hour race has thirty stops in it and a
/// strip listing them is a spreadsheet; the ones you can act on are the next
/// couple, with the count of the rest stated so nothing is hidden.
/// </summary>
public static class StintPlanFormat
{
    /// <summary>How many stops fit on the strip when they're all that's left.</summary>
    private const int ShownWhenAllFit = 3;

    /// <summary>How many fit once "+n more" is sharing the line with them.</summary>
    private const int ShownWithOverflow = 2;

    /// <summary>The plan itself, e.g. "L18 · 62L   L37 · 62L   L54 · 41L".</summary>
    public static string Stops(in StintPlan plan, FuelUnit unit)
    {
        if (!plan.HasPlan)
        {
            return TelemetryFormat.Placeholder;
        }

        var label = UnitFormat.FuelLabel(unit);
        var text = new StringBuilder();

        for (var i = 0; i < Shown(plan); i++)
        {
            if (i > 0)
            {
                text.Append("   ");
            }

            var stop = plan.Stops[i];
            text.Append('L')
                .Append(stop.OnLap.ToString(CultureInfo.InvariantCulture))
                .Append(" · ")
                .Append(UnitFormat.FuelWhole(stop.FuelLiters, unit))
                .Append(label);
        }

        return text.ToString();
    }

    /// <summary>
    /// The stops the strip didn't have room for, e.g. "+4 more"; empty when they
    /// all fit. Without it the plan would look like the whole race.
    /// </summary>
    public static string More(in StintPlan plan)
    {
        if (!plan.HasPlan)
        {
            return string.Empty;
        }

        var hidden = plan.Stops.Count - Shown(plan);
        return hidden <= 0
            ? string.Empty
            : "+" + hidden.ToString(CultureInfo.InvariantCulture) + " more";
    }

    private static int Shown(in StintPlan plan) =>
        plan.Stops.Count <= ShownWhenAllFit ? plan.Stops.Count : ShownWithOverflow;
}
