using IRacingOverlay.Core.Fuel;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Strategy;

public class PitWindowCalculatorTests
{
    // The worked example throughout: a 65 L tank at 2.5 L/lap, so one fill covers
    // 26 laps, or 25.5 after the half-lap buffer the "add" figure also reserves.
    private const double Capacity = 65;
    private const double Burn = 2.5;

    [Fact]
    public void OneStopRace_NamesBothEdgesAndCountsDownToTheOpening()
    {
        // Starting lap 13 with 29 laps left, so the flag falls on lap 41. One fill
        // covers 25.5 laps, so the earliest stop that still reaches the finish is
        // lap 16. 45 L is 18 laps of running, which takes the car to the end of
        // lap 30.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.True(window.HasWindow);
        Assert.Equal(16, window.OpensOnLap);
        Assert.Equal(30, window.ClosesOnLap);
        Assert.Equal(3, window.LapsUntilOpen);
        Assert.False(window.IsOpen);
        Assert.True(window.OneFillReachesFinish);
    }

    [Fact]
    public void InsideTheWindow_CountsDownToTheClosingEdgeInstead()
    {
        // Same race, three laps later: the window has opened, and what matters now
        // is how long it stays open.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 26, willFinish: false),
            currentLap: 16,
            lapFraction: 0,
            currentFuelLiters: 37.5,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.True(window.IsOpen);
        Assert.Equal(16, window.OpensOnLap);
        Assert.Equal(30, window.ClosesOnLap);
        Assert.Equal(0, window.LapsUntilOpen);
        Assert.Equal(14, window.LapsUntilClose);
    }

    [Fact]
    public void ClosingEdgeHoldsStillAcrossALap()
    {
        // The failure this guards against: measure "laps in the tank" from a car
        // half way round and the fuel for the half already driven has gone, so a
        // naive floor drops the closing lap by one part way through every lap.
        // Both terms shrink together, so the answer must not move.
        // 46 L is 18.4 laps of running, so the tank sees out lap 30 whatever
        // fraction of lap 13 has already been driven off it.
        var atLine = Closing(lapFraction: 0, fuelLiters: 46);
        var partWay = Closing(lapFraction: 0.6, fuelLiters: 46 - 0.6 * Burn);
        var nearlyRound = Closing(lapFraction: 0.99, fuelLiters: 46 - 0.99 * Burn);

        Assert.Equal(30, atLine);
        Assert.Equal(30, partWay);
        Assert.Equal(30, nearlyRound);
    }

    [Fact]
    public void TankReachesTheFinish_HasNoWindow()
    {
        // No stop to place. The strip is absent rather than naming laps for a
        // stop nobody is making.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 10, willFinish: true),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.False(window.HasWindow);
    }

    [Fact]
    public void MultiStopRace_OpensImmediatelyAndSaysTheFillWontFinish()
    {
        // 40 laps left needs 100 L against a 65 L tank, so the next fill was never
        // going to reach the flag. There is no earliest useful lap - stopping now
        // wastes nothing - so the window is bounded only by the tank: 30 L is 12
        // laps of running, taking the car to the end of lap 24.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 40, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 30,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.True(window.HasWindow);
        Assert.False(window.OneFillReachesFinish);
        Assert.True(window.IsOpen);
        Assert.Equal(13, window.OpensOnLap);
        Assert.Equal(24, window.ClosesOnLap);
    }

    [Fact]
    public void OpeningEdgeAlreadyPassed_ClampsToTheCurrentLap()
    {
        // A one-stop race joined late: one fill has reached the finish for laps
        // now, so the window opened before the driver got here. Naming a lap in
        // the past would read as a stop already missed.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 12, willFinish: false),
            currentLap: 30,
            lapFraction: 0,
            currentFuelLiters: 20,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.Equal(30, window.OpensOnLap);
        Assert.Equal(37, window.ClosesOnLap);
        Assert.True(window.IsOpen);
        Assert.True(window.OneFillReachesFinish);
    }

    [Fact]
    public void NotEnoughFuelToFinishTheLap_ClosesOnTheCurrentLap()
    {
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 20, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 1.4,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.True(window.HasWindow);
        Assert.Equal(13, window.ClosesOnLap);
        Assert.Equal(0, window.LapsUntilClose);
        Assert.True(window.IsOpen);
    }

    [Fact]
    public void NoTankCapacity_HasNoWindow()
    {
        // Degrades to nothing exactly as the tank gauge does: without a capacity
        // the opening edge would be a guess at how big a fill can be.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: 0);

        Assert.False(window.HasWindow);
    }

    [Fact]
    public void NoBurnAverageYet_HasNoWindow()
    {
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: null,
            tankCapacityLiters: Capacity);

        Assert.False(window.HasWindow);
    }

    [Fact]
    public void NoRaceLengthKnown_HasNoWindow()
    {
        var window = PitWindowCalculator.Compute(
            FuelStrategy.Unknown,
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.False(window.HasWindow);
    }

    [Fact]
    public void NoLapNumberYet_HasNoWindow()
    {
        // Before the green there is no lap to count from, and a window drawn from
        // lap 0 would name laps that aren't the ones on the dash.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 0,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.False(window.HasWindow);
    }

    [Fact]
    public void TankTooSmallForALap_HasNoWindow()
    {
        // A fill that can't cover a lap has no window to name. Guards the
        // arithmetic against a capacity the sim reported in the wrong unit.
        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: 3);

        Assert.False(window.HasWindow);
    }

    [Fact]
    public void SafetyMarginPushesTheOpeningLater()
    {
        var withoutBuffer = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity,
            safetyMarginLaps: 0);

        var withBuffer = PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity,
            safetyMarginLaps: 2);

        Assert.Equal(15, withoutBuffer.OpensOnLap);
        Assert.Equal(17, withBuffer.OpensOnLap);
    }

    [Fact]
    public void OpeningLapIsTheFirstOneWhoseFillFitsInTheTank()
    {
        // The check that ties the window to the figure drawn beside it: stopping on
        // the opening lap asks for a fill the tank can take, and stopping a lap
        // earlier does not. A window that said "stop now" while ADD named more
        // litres than the tank holds would be the bug the ADD cap was written for.
        const double safety = 0.5;
        const int lap = 13;
        const int raceLaps = 29;

        var window = PitWindowCalculator.Compute(
            Strategy(raceLaps, willFinish: false),
            currentLap: lap,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity,
            safetyMarginLaps: safety);

        // Stopping at the end of lap L means L - lap + 1 laps have been driven off
        // the race's remaining count.
        var lapsLeftAfterOpeningStop = raceLaps - (window.OpensOnLap - lap + 1);

        Assert.True(FillFor(lapsLeftAfterOpeningStop, safety) <= Capacity);
        Assert.True(FillFor(lapsLeftAfterOpeningStop + 1, safety) > Capacity);
    }

    /// <summary>What the strategy would ask to be added, arriving at a stop with a
    /// dry tank and this many laps left.</summary>
    private static double FillFor(int lapsLeft, double safety) =>
        FuelStrategyCalculator.Compute(
            currentFuelLiters: 0,
            averageLitersPerLap: Burn,
            raceLapsRemaining: lapsLeft,
            safetyMarginLaps: safety,
            tankCapacityLiters: 0).FuelToAddLiters ?? 0;

    private static int Closing(double lapFraction, double fuelLiters) =>
        PitWindowCalculator.Compute(
            Strategy(raceLaps: 29, willFinish: false),
            currentLap: 13,
            lapFraction,
            fuelLiters,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity).ClosesOnLap;

    private static FuelStrategy Strategy(double raceLaps, bool willFinish) =>
        new(
            RaceLapsRemaining: raceLaps,
            FuelToFinishLiters: raceLaps * Burn,
            MarginLaps: willFinish ? 1 : -1,
            FuelToAddLiters: 10,
            AdditionalStops: 0,
            SaveTargetLitersPerLap: 2.0,
            WillFinish: willFinish);
}
