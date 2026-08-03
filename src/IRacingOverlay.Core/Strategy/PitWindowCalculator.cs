using IRacingOverlay.Core.Fuel;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Says <b>when</b> to stop. The fuel widget has always known how much to add;
/// it has never named the laps the stop can be taken on, which is the half of
/// the question a race engineer actually answers on the radio.
///
/// Two edges, both arithmetic over numbers already measured:
///
/// <list type="bullet">
/// <item><b>Opens</b> at the earliest lap from which one fill still reaches the
/// finish. Before that lap the fill needed is bigger than the tank, so stopping
/// throws a tankful away.</item>
/// <item><b>Closes</b> at the last lap the fuel in the tank can complete. After
/// that the car is dry.</item>
/// </list>
///
/// Nothing here is modelled. The burn is the driver's own rolling average, the
/// capacity is the sim's, and the race length is the sim's lap count (or its
/// clock over the driver's own lap time). Where the capacity is absent the
/// window is absent too, exactly as the tank gauge is - the opening edge cannot
/// be honest without it.
/// </summary>
public static class PitWindowCalculator
{
    /// <summary>
    /// Computes the window, or returns <see cref="PitWindow.None"/> when there
    /// isn't one to draw.
    /// </summary>
    /// <param name="strategy">The fuel picture - supplies the race length and
    /// whether a stop is needed at all.</param>
    /// <param name="currentLap">The lap the player is on, which is what turns
    /// laps-from-now into lap numbers on the dash.</param>
    /// <param name="lapFraction">How far round that lap the car is (iRacing's
    /// <c>LapDistPct</c>). Without it the closing edge would creep back a lap as
    /// the tank drained through a lap it had already been counted against.</param>
    /// <param name="currentFuelLiters">Fuel in the tank now, which sets the
    /// closing edge.</param>
    /// <param name="averageLitersPerLap">The measured burn both edges are scaled
    /// by.</param>
    /// <param name="tankCapacityLiters">Usable capacity; 0 when the sim hasn't
    /// reported it, which suppresses the window.</param>
    /// <param name="safetyMarginLaps">The same buffer the "add" figure carries,
    /// so the window and the litres beside it can't contradict each other.</param>
    public static PitWindow Compute(
        in FuelStrategy strategy,
        int currentLap,
        double lapFraction,
        double currentFuelLiters,
        double? averageLitersPerLap,
        double tankCapacityLiters,
        double safetyMarginLaps = 0.5)
    {
        // Reaching the finish on what's in the tank is not a decision - the same
        // reason the push-or-save strip stays away until there is one.
        if (strategy.WillFinish)
        {
            return PitWindow.None;
        }

        if (averageLitersPerLap is not > 0.0
            || tankCapacityLiters <= 0.0
            || strategy.RaceLapsRemaining is not { } raceLaps
            || raceLaps < 1
            || currentLap < 1)
        {
            return PitWindow.None;
        }

        var burn = averageLitersPerLap.Value;

        // What one stop buys, in laps, after the same buffer the "add" figure
        // reserves. A tank that can't cover a lap has no window to name.
        var lapsPerFill = tankCapacityLiters / burn - safetyMarginLaps;
        if (lapsPerFill < 1.0)
        {
            return PitWindow.None;
        }

        // iRacing counts the lap in progress in both the lap number and the laps
        // remaining, so the final lap's number is one less than their sum.
        var finalLap = currentLap + (int)raceLaps - 1;

        // Stop at the end of lap L and there are (finalLap - L) laps left to
        // cover, which one fill does when finalLap - L <= lapsPerFill.
        var opens = (int)Math.Ceiling(finalLap - lapsPerFill);

        // The last lap the tank can complete. The fuel left covers so many laps of
        // running from here, of which the rest of the lap in progress takes the
        // first slice - so the whole laps that follow the current one are what's
        // left after it. Subtracting that slice is also what keeps the edge still:
        // both terms shrink together as the lap is driven, so the answer only
        // moves when the burn average does, rather than creeping back a lap every
        // time round.
        var lapsInTank = Math.Max(0.0, currentFuelLiters) / burn;
        var lapsAfterThisOne = lapsInTank - (1.0 - Math.Clamp(lapFraction, 0.0, 1.0));

        // The nudge is against binary rounding, not against running dry: the two
        // terms above are a difference of quotients, so a whole number can arrive
        // a fraction of a microlitre short and drop the edge a whole lap.
        var closes = Math.Max(currentLap, currentLap + (int)Math.Floor(lapsAfterThisOne + 1e-6));

        // A window that closes before it opens means no single stop can both come
        // late enough to reach the finish and early enough to beat running dry -
        // i.e. more than one stop is owed. Then there is no earliest useful lap:
        // the fill was never going to reach the flag, so nothing is wasted by
        // taking it now, and the window is bounded only by the tank.
        var oneFillReachesFinish = opens <= closes;
        if (!oneFillReachesFinish || opens < currentLap)
        {
            opens = currentLap;
        }

        var isOpen = currentLap >= opens;

        return new PitWindow(
            OpensOnLap: opens,
            ClosesOnLap: closes,
            LapsUntilOpen: isOpen ? 0 : opens - currentLap,
            LapsUntilClose: Math.Max(0, closes - currentLap),
            IsOpen: isOpen,
            OneFillReachesFinish: oneFillReachesFinish);
    }
}
