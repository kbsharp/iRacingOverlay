namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// What a pit stop costs right now, with the field gathered up behind a pace car.
///
/// This is the single biggest strategy swing in any race that has full-course
/// cautions, and it is a decision made in the seconds after the flag comes out:
/// the lane is about to fill, and going a lap later can cost the whole gain. The
/// figure is measured off the field exactly as the green-flag one is, and the
/// number of stops behind it travels with it - a caution empties the pit lane
/// into itself, so the sample either arrives in a bunch or the strip stays silent.
/// </summary>
/// <param name="LossSeconds">The measured cost of stopping under this caution.</param>
/// <param name="GreenLossSeconds">What the same stop costs under green, when that
/// has been learned too - the comparison that turns the figure into a decision.
/// Null early in a race that went yellow before anyone stopped under green.</param>
/// <param name="SampleCount">How many caution stops the median rests on, stated on
/// the readout so a thin sample can be seen for what it is.</param>
public readonly record struct CautionStop(
    double LossSeconds,
    double? GreenLossSeconds,
    int SampleCount)
{
    /// <summary>No price: no caution flying, or none measured under one yet.</summary>
    public static CautionStop None { get; } = new(0, null, 0);

    /// <summary>True when there is a measured caution cost to show.</summary>
    public bool HasPrice => SampleCount > 0;

    /// <summary>
    /// What stopping now saves against stopping under green, or null when the green
    /// cost isn't known yet or the caution stop isn't actually cheaper.
    ///
    /// Null rather than a negative number in that last case on purpose: "saves -2s"
    /// is a figure to decode, and a caution stop that isn't cheaper is simply a
    /// stop, which the strip above already prices.
    /// </summary>
    public double? SavingSeconds =>
        HasPrice && GreenLossSeconds is { } green && green > LossSeconds
            ? green - LossSeconds
            : null;
}
