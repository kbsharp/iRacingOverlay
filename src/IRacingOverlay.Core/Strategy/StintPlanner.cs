using IRacingOverlay.Core.Fuel;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Lays the rest of the race out as stops: which lap each one falls on and how
/// much goes in. The widget could already count them (<c>+2 stops</c>); this
/// places them.
///
/// The rule is the one an engineer actually uses - <b>run every stint as long as
/// the fuel allows, and take only what's needed at the last stop</b>. Stopping
/// earlier than you must adds a stop or throws away fuel you'd already paid to
/// carry, so the latest legal lap is the plan, and every earlier lap is a choice
/// the driver can make against it.
///
/// Nothing is modelled. The first stop lands on the pit window's own closing lap
/// - the last lap the fuel in the tank completes - so the plan and the window
/// drawn above it can never name two different laps for the same stop. Each stint
/// after that is a tankful at the driver's measured burn, less the same half-lap
/// buffer the <b>Add</b> figure reserves.
///
/// It refuses in exactly the cases the pit window refuses, because it is built on
/// the window: no burn average, no tank capacity, no race length, no lap number,
/// or a tank that can't cover a lap.
/// </summary>
public static class StintPlanner
{
    /// <summary>
    /// A plan longer than this is a spreadsheet, not a call - and the only way to
    /// reach it is a race length or a burn that has arrived nonsense. The loop
    /// terminates on its own (every stint is at least a lap); this is the guard
    /// against drawing a thousand of them.
    /// </summary>
    private const int MaxStops = 50;

    /// <summary>
    /// Builds the plan, or returns <see cref="StintPlan.None"/> when there isn't
    /// one worth drawing. Arguments are the pit window's, and are passed straight
    /// through to it.
    /// </summary>
    public static StintPlan Compute(
        in FuelStrategy strategy,
        int currentLap,
        double lapFraction,
        double currentFuelLiters,
        double? averageLitersPerLap,
        double tankCapacityLiters,
        double safetyMarginLaps = 0.5)
    {
        var window = PitWindowCalculator.Compute(
            strategy,
            currentLap,
            lapFraction,
            currentFuelLiters,
            averageLitersPerLap,
            tankCapacityLiters,
            safetyMarginLaps);

        if (!window.HasWindow
            || averageLitersPerLap is not { } burn
            || strategy.RaceLapsRemaining is not { } raceLaps)
        {
            return StintPlan.None;
        }

        // iRacing counts the lap in progress in both the lap number and the laps
        // remaining, so the final lap's number is one less than their sum - the
        // same arithmetic the window's opening edge uses.
        var finalLap = currentLap + (int)raceLaps - 1;

        // Whole laps a fresh tankful is planned to cover. The window has already
        // established this is at least one.
        var stintLaps = (int)Math.Floor(tankCapacityLiters / burn - safetyMarginLaps);

        // The tank sees the flag out: no stop to place. Checked before the list is
        // allocated, because this runs on every frame of a race that may not have
        // a plan in it at all.
        if (window.ClosesOnLap >= finalLap)
        {
            return StintPlan.None;
        }

        var bufferLiters = burn * safetyMarginLaps;
        var stops = new List<PlannedStop>();
        var lap = window.ClosesOnLap;

        while (lap < finalLap && stops.Count < MaxStops)
        {
            var lapsAfterTheStop = finalLap - lap;
            var needed = lapsAfterTheStop * burn + bufferLiters;
            var isFinal = needed <= tankCapacityLiters;

            stops.Add(new PlannedStop(lap, Math.Min(tankCapacityLiters, needed), isFinal));

            if (isFinal)
            {
                break;
            }

            lap += stintLaps;
        }

        return new StintPlan(stops);
    }
}
