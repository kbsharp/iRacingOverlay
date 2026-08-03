namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// One stop in the plan: the lap it falls on and the fill it takes.
/// </summary>
/// <param name="OnLap">The lap at the end of which the stop is taken - a lap
/// number off the driver's own dash, not a count of laps from now.</param>
/// <param name="FuelLiters">What goes in. A tankful at every stop but the last,
/// which takes only what the rest of the race needs.</param>
/// <param name="IsFinal">Whether this is the stop that reaches the flag.</param>
public readonly record struct PlannedStop(int OnLap, double FuelLiters, bool IsFinal);

/// <summary>
/// Where the remaining stops fall, in lap numbers and litres.
///
/// The fuel widget has always been able to count the stops still owed; this says
/// <b>where</b> they land, which for an endurance stint is the decision - when to
/// warn a team-mate, when the tyres come off with it, whether a safety car three
/// laps from now is worth reacting to.
/// </summary>
/// <param name="Stops">The stops, in the order they come. Empty when there is no
/// plan to draw.</param>
public readonly record struct StintPlan(IReadOnlyList<PlannedStop> Stops)
{
    /// <summary>No plan to draw: the tank reaches the finish, the inputs aren't
    /// known, or a single stop covers the race.</summary>
    public static StintPlan None { get; } = new([]);

    /// <summary>
    /// True only from two stops upward. A one-stop plan would say nothing the
    /// panel doesn't already: its lap is the pit window's closing edge and its
    /// fill is the <b>Add</b> figure, both already on screen a few pixels away.
    /// The plan earns its space when there is a sequence to see.
    /// </summary>
    public bool HasPlan => Stops.Count >= 2;
}
