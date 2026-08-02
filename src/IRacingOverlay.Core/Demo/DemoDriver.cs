namespace IRacingOverlay.Core.Demo;

/// <summary>
/// One car on a simulated grid, as laid out by <see cref="DemoFieldBuilder"/>:
/// who they are, which class they run, how fast they lap, and where they start
/// on track. The simulated telemetry source turns these into per-frame
/// <c>CarTelemetry</c> and roster entries.
/// </summary>
/// <param name="CarIdx">Index into the field. Always contiguous from 0, and 0 is
/// the player - the simulated source indexes per-car arrays by this.</param>
/// <param name="LapSeconds">This car's lap time on the demo's compressed cadence.
/// Always positive: the source divides session time by it.</param>
/// <param name="StartProgressLaps">Total race progress (laps plus fraction) the
/// car is seeded at, which is what spaces the pack around the player.</param>
public sealed record DemoDriver(
    int CarIdx,
    string Name,
    string Number,
    int IRating,
    string License,
    int ClassIndex,
    double LapSeconds,
    double StartProgressLaps,
    bool InPits);
