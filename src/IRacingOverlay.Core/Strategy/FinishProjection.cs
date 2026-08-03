namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Where the player finishes if the last minute of racing carries on to the flag.
///
/// Every figure is one the driver already owns: a position in their own class, a
/// count of places, and the laps the projection was run over.
/// </summary>
/// <param name="ClassPosition">Projected class position at the flag.</param>
/// <param name="CurrentClassPosition">Class position right now - what the
/// projection is a change <i>from</i>.</param>
/// <param name="PositionsGained">Places made up between here and the flag;
/// negative means places lost, zero means holding station.</param>
/// <param name="LapsRemaining">Laps the closing rates were run forward over.</param>
/// <param name="RatedRivals">In-class cars whose gap had a confident rate. The
/// rest were taken as holding station, so this is the sample the answer rests
/// on.</param>
public readonly record struct FinishProjection(
    int ClassPosition,
    int CurrentClassPosition,
    int PositionsGained,
    int LapsRemaining,
    int RatedRivals)
{
    /// <summary>No projection: not a race, the flag too far out to project to, or
    /// no rival's gap moving in a way the last minute can vouch for.</summary>
    public static FinishProjection None { get; } = new(0, 0, 0, 0, 0);

    public bool HasProjection => ClassPosition > 0;
}
