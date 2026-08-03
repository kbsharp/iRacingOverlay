namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// The stint, priced: which way its laps are going, and - when that is a loss and
/// the lane's cost is known - how long the stint is worth staying out for.
/// </summary>
/// <param name="Pace">The measured trend, straight from
/// <see cref="StintPaceTracker"/>.</param>
/// <param name="WorthwhileLaps">The stint length at which the lap time given up to
/// the trend has added up to one pit stop. Null when the laps are getting quicker
/// (there is nothing being given up), when no pit loss has been learned, or when
/// the answer lies further past the laps actually driven than they can speak to.</param>
/// <param name="PitLossSeconds">The learned cost of a stop the answer was weighed
/// against, shown so the driver can see what it assumed.</param>
public readonly record struct StintOutlook(
    StintPace Pace,
    int? WorthwhileLaps,
    double? PitLossSeconds)
{
    /// <summary>Nothing to say about this stint yet.</summary>
    public static StintOutlook None { get; } = new(StintPace.None, null, null);

    public bool HasOutlook => Pace.IsKnown;
}
