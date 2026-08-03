using System.Globalization;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Formatting;

/// <summary>
/// Display strings for the stint outlook.
///
/// The headline is signed, because the sign <i>is</i> the reading: a stint still
/// coming to the driver and one going away from them are opposite calls, and the
/// same 0.14 belongs to both. Two decimals, the same precision the delta bar uses,
/// because a hundredth a lap is what a stint's worth of laps is made of.
/// </summary>
public static class StintOutlookFormat
{
    /// <summary>The trend itself, e.g. "+0.14s/lap" - positive is time going away.</summary>
    public static string Trend(in StintOutlook outlook) =>
        outlook.HasOutlook
            ? DeltaFormat.Signed(outlook.Pace.SecondsLostPerLap) + "s/lap"
            : TelemetryFormat.Placeholder;

    /// <summary>
    /// How long the stint is worth, e.g. "worth ~19 laps"; empty while the laps are
    /// getting quicker, before the lane's cost is known, or when the answer would
    /// be about laps nobody has driven. The tilde is doing real work - this is a
    /// horizon, not a lap number.
    /// </summary>
    public static string Worth(in StintOutlook outlook) =>
        outlook.HasOutlook && outlook.WorthwhileLaps is { } laps
            ? "worth ~" + laps.ToString(CultureInfo.InvariantCulture) + " laps"
            : string.Empty;

    /// <summary>
    /// The working behind the headline, e.g. "lap 12 · 8 laps fitted · vs 29s to
    /// pit" - where in the stint the driver is, how big a sample said so, and the
    /// stop cost the horizon was weighed against.
    /// </summary>
    public static string Working(in StintOutlook outlook)
    {
        if (!outlook.HasOutlook)
        {
            return string.Empty;
        }

        var text = "lap " + outlook.Pace.StintLap.ToString(CultureInfo.InvariantCulture)
            + " · " + outlook.Pace.LapsFitted.ToString(CultureInfo.InvariantCulture)
            + " laps fitted";

        if (outlook.WorthwhileLaps is not null && outlook.PitLossSeconds is { } loss)
        {
            text += " · vs " + loss.ToString("0", CultureInfo.InvariantCulture) + "s to pit";
        }

        return text;
    }
}
