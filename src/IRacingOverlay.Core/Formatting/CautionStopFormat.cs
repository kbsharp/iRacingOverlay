using System.Globalization;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Formatting;

/// <summary>
/// Display strings for the caution-stop price.
///
/// Whole seconds, like every other pit-loss figure on this widget - the median of
/// a dozen stops does not know its own tenths, and quoting them would claim a
/// precision the measurement hasn't got. The saving leads with a verb ("saves
/// 18s") for the same reason the push-or-save strip says "SAVING COSTS": a bare
/// signed number next to another number is one more thing to decode.
/// </summary>
public static class CautionStopFormat
{
    /// <summary>What the stop costs under this caution, e.g. "11s".</summary>
    public static string Cost(in CautionStop stop) =>
        stop.HasPrice ? Seconds(stop.LossSeconds) + "s" : TelemetryFormat.Placeholder;

    /// <summary>
    /// What stopping now saves against green, e.g. "saves 18s"; empty until the
    /// green cost is known, or when the caution stop isn't cheaper - in which case
    /// there is no gain to name and the cost above already says everything.
    /// </summary>
    public static string Saving(in CautionStop stop) =>
        stop.SavingSeconds is { } saving ? "saves " + Seconds(saving) + "s" : string.Empty;

    /// <summary>
    /// The working: what the comparison was against and how big a sample said so -
    /// "vs 29s green · 5 caution stops". The count is not decoration; three stops
    /// and twelve are different degrees of confidence in the same figure, and this
    /// is the only place the driver can tell them apart.
    /// </summary>
    public static string Working(in CautionStop stop)
    {
        if (!stop.HasPrice)
        {
            return string.Empty;
        }

        var sample = stop.SampleCount.ToString(CultureInfo.InvariantCulture)
            + (stop.SampleCount == 1 ? " caution stop" : " caution stops");

        return stop.GreenLossSeconds is { } green
            ? "vs " + Seconds(green) + "s green · " + sample
            : sample;
    }

    private static string Seconds(double value) =>
        value.ToString("0", CultureInfo.InvariantCulture);
}
