using System.Globalization;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Formatting;

/// <summary>
/// Display strings for the projected finishing position.
///
/// A bare <c>P8</c> among the relative's rows would be one more number to decode -
/// the failure that switched the catch/defend column off - so the strip is written
/// as a sentence: the position carries a label, the change says what it is a
/// change <i>from</i>, and the assumption behind the whole thing is stated on the
/// same line rather than left for the driver to infer.
/// </summary>
public static class FinishFormat
{
    /// <summary>The projected class position, e.g. "P8".</summary>
    public static string Position(in FinishProjection projection) =>
        projection.HasProjection
            ? "P" + projection.ClassPosition.ToString(CultureInfo.InvariantCulture)
            : TelemetryFormat.Placeholder;

    /// <summary>
    /// What that is a change from, e.g. "▲2 from here", "▼1 from here", or
    /// "holding P8" when nobody is going anywhere. Naming the change rather than
    /// only the destination is what stops "P8" reading as a fact about now.
    /// </summary>
    public static string Change(in FinishProjection projection)
    {
        if (!projection.HasProjection)
        {
            return string.Empty;
        }

        var gained = projection.PositionsGained;
        if (gained == 0)
        {
            return "holding P"
                + projection.CurrentClassPosition.ToString(CultureInfo.InvariantCulture);
        }

        var glyph = gained > 0 ? "▲" : "▼";
        return glyph
            + Math.Abs(gained).ToString(CultureInfo.InvariantCulture)
            + " from here";
    }

    /// <summary>
    /// The assumption, stated: "over 6 laps at current pace". Both halves matter -
    /// the horizon the rates were run over, and the fact that they were simply run
    /// forward rather than raced.
    /// </summary>
    public static string Basis(in FinishProjection projection)
    {
        if (!projection.HasProjection)
        {
            return string.Empty;
        }

        var laps = projection.LapsRemaining.ToString(CultureInfo.InvariantCulture);
        var lapWord = projection.LapsRemaining == 1 ? " lap" : " laps";

        return "over " + laps + lapWord + " at current pace";
    }
}
