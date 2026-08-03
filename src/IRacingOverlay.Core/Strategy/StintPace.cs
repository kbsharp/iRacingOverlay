namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// How this stint's lap times are moving, measured off the driver's own laps by
/// <see cref="StintPaceTracker"/>.
/// </summary>
/// <param name="SecondsLostPerLap">Lap time given up with each further lap of the
/// stint. Positive means the laps are getting slower; negative means they are
/// still coming to the driver.</param>
/// <param name="LapsFitted">Clean laps the slope was fitted through, after the
/// outliers were dropped - the sample the reading rests on.</param>
/// <param name="StintLap">Laps completed in this stint. The trend describes these
/// laps and no others, so it also bounds how far past them it may be read.</param>
public readonly record struct StintPace(
    double SecondsLostPerLap,
    int LapsFitted,
    int StintLap)
{
    /// <summary>Nothing to report: too few clean laps in the stint, or a trend too
    /// small to survive being rounded to the precision it would be shown at.</summary>
    public static StintPace None { get; } = new(0, 0, 0);

    public bool IsKnown => LapsFitted > 0;
}
