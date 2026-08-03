using IRacingOverlay.Core.Fuel;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Prices the two ways out of being short on fuel.
///
/// The fuel widget already computes the burn that would just reach the finish on
/// what is in the tank (<see cref="FuelStrategy.SaveTargetLitersPerLap"/>). What
/// it never said is what driving to that number costs - so a driver could see the
/// target and still have no idea whether it beat simply stopping. This puts both
/// on the same scale: the lap time given up between here and the flag, against
/// the seconds a stop takes (<see cref="PitLossTracker"/>).
///
/// Both figures are measured - one off the driver's own laps, one off the field's
/// stops - and both are in seconds, which is the whole point. No verdict is
/// returned. Two numbers in the same unit are the sentence; a recommendation
/// would only hide which of them was doing the work.
///
/// There is a <b>third</b> way out that real races take far more often than
/// either of those: stop, but only for the litres you're short. That is priced
/// too, and priced honestly - the sim publishes no fill rate, so the stationary
/// half of a stop can't be computed, but the shortest stop the field has actually
/// made is a measurement of what a short stop costs here. It only appears when the
/// fill really is a splash and the field's quickest stop is meaningfully quicker
/// than its typical one; otherwise there is no third option to name.
/// </summary>
public static class FuelSavePlanner
{
    /// <summary>
    /// The largest fill that still counts as a splash, as a fraction of the tank.
    /// Beyond it, quoting the field's quickest stop would be quoting somebody
    /// else's short stop against your long one.
    /// </summary>
    private const double MaxSplashFraction = 0.25;

    /// <summary>
    /// How much quicker the field's fastest stop has to be than its typical one
    /// before a splash is a separate option rather than the same call twice. Under
    /// this the lane simply doesn't vary much here, and two near-identical numbers
    /// side by side are noise.
    /// </summary>
    private const double MinSplashSavingSeconds = 2.0;

    /// <summary>
    /// Prices the choice, or returns <see cref="FuelSavePlan.None"/> when there
    /// isn't one to price.
    /// </summary>
    /// <param name="strategy">The fuel picture - supplies the save target, the laps
    /// left, and whether saving is needed at all.</param>
    /// <param name="averageLitersPerLap">The current burn, which is what the target
    /// is a reduction from.</param>
    /// <param name="cost">What saving costs this driver, learned from their laps.</param>
    /// <param name="pitLossSeconds">The alternative, when it is known.</param>
    /// <param name="fastestPitLossSeconds">The quickest stop the field has made,
    /// which stands in for a splash. Null until enough stops have been seen.</param>
    /// <param name="tankCapacityLiters">Usable capacity, which is what decides
    /// whether the fill being priced is a splash at all; 0 when the sim hasn't
    /// reported it, which suppresses the splash figure rather than guessing.</param>
    public static FuelSavePlan Compute(
        in FuelStrategy strategy,
        double? averageLitersPerLap,
        in SaveCostEstimate cost,
        double? pitLossSeconds,
        double? fastestPitLossSeconds = null,
        double tankCapacityLiters = 0)
    {
        // Making it on what's in the tank is not a decision. The strip appears
        // only while there is one.
        if (strategy.WillFinish || !cost.IsKnown)
        {
            return FuelSavePlan.None;
        }

        if (strategy.SaveTargetLitersPerLap is not { } target
            || strategy.RaceLapsRemaining is not { } laps
            || averageLitersPerLap is not { } burn)
        {
            return FuelSavePlan.None;
        }

        var saving = burn - target;
        if (saving <= 0 || laps < 1)
        {
            return FuelSavePlan.None;
        }

        // The slope describes the laps the driver has actually driven. Reading it
        // one whole observed range past the leanest of them is already generous;
        // beyond that the answer would be about laps nobody has driven, which is
        // how a measured number turns into a modelled one.
        if (target < cost.LowestObservedLitersPerLap - cost.ObservedSpreadLitersPerLap)
        {
            return FuelSavePlan.None;
        }

        var perLap = cost.SecondsPerLiter * saving;
        var wholeLaps = (int)laps;
        var loss = pitLossSeconds is > 0 ? pitLossSeconds : null;

        return new FuelSavePlan(
            CostPerLapSeconds: perLap,
            LapsRemaining: wholeLaps,
            TotalCostSeconds: perLap * wholeLaps,
            PitLossSeconds: loss,
            SplashLossSeconds: SplashLoss(strategy, loss, fastestPitLossSeconds, tankCapacityLiters));
    }

    /// <summary>
    /// The splash figure, when there is one worth naming. Everything here is a
    /// gate rather than a calculation: the number itself is a stop somebody
    /// actually made.
    /// </summary>
    private static double? SplashLoss(
        in FuelStrategy strategy,
        double? pitLossSeconds,
        double? fastestPitLossSeconds,
        double tankCapacityLiters)
    {
        if (pitLossSeconds is not { } typical
            || fastestPitLossSeconds is not > 0
            || tankCapacityLiters <= 0
            || strategy.FuelToAddLiters is not { } fill)
        {
            return null;
        }

        // A stop is only a splash if what goes in is a splash. Beyond a quarter of
        // a tank this would be quoting somebody else's short stop against a long one.
        if (fill > tankCapacityLiters * MaxSplashFraction)
        {
            return null;
        }

        // The lane barely varies here, so "stop" and "splash" are the same call
        // written twice.
        var fastest = fastestPitLossSeconds.Value;
        return typical - fastest >= MinSplashSavingSeconds ? fastest : null;
    }
}
