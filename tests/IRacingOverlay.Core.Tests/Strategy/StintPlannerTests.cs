using IRacingOverlay.Core.Fuel;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Tests.Strategy;

public class StintPlannerTests
{
    // The same worked example the pit window uses: a 65 L tank at 2.5 L/lap, so
    // one fill covers 26 laps bone dry, or 25 whole laps after the half-lap buffer.
    private const double Capacity = 65;
    private const double Burn = 2.5;

    [Fact]
    public void TwoStopRace_NamesEveryStopAndFillsToCapacityUntilTheLast()
    {
        // Lap 1 of a 60-lap race on a full tank. 26 laps in the tank sees out lap
        // 26; a fill there leaves 34 laps, which needs 86 L against a 65 L tank, so
        // it's a tankful and another stop follows 25 laps later on lap 51. From
        // there 9 laps remain, needing 22.5 L plus the 1.25 L buffer.
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 60, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.True(plan.HasPlan);
        Assert.Equal(2, plan.Stops.Count);

        Assert.Equal(26, plan.Stops[0].OnLap);
        Assert.Equal(65, plan.Stops[0].FuelLiters, 3);
        Assert.False(plan.Stops[0].IsFinal);

        Assert.Equal(51, plan.Stops[1].OnLap);
        Assert.Equal(23.75, plan.Stops[1].FuelLiters, 3);
        Assert.True(plan.Stops[1].IsFinal);
    }

    [Fact]
    public void FirstStopLandsOnThePitWindowsClosingLap()
    {
        // The two strips are drawn one above the other. If they ever named
        // different laps for the same stop the panel would be arguing with itself,
        // so the plan is built on the window rather than beside it.
        var strategy = Strategy(raceLaps: 60, willFinish: false);

        var window = PitWindowCalculator.Compute(
            strategy, currentLap: 4, lapFraction: 0.4, currentFuelLiters: 52,
            averageLitersPerLap: Burn, tankCapacityLiters: Capacity);

        var plan = StintPlanner.Compute(
            strategy, currentLap: 4, lapFraction: 0.4, currentFuelLiters: 52,
            averageLitersPerLap: Burn, tankCapacityLiters: Capacity);

        Assert.True(plan.HasPlan);
        Assert.Equal(window.ClosesOnLap, plan.Stops[0].OnLap);
    }

    [Fact]
    public void StopCountAgreesWithTheAddFiguresStopCount()
    {
        // "+2 stops" beside ADD and a plan listing three of them are the same claim
        // made twice; they have to match or one of them is lying.
        var strategy = FuelStrategyCalculator.Compute(
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            raceLapsRemaining: 60,
            tankCapacityLiters: Capacity);

        var plan = StintPlanner.Compute(
            strategy, currentLap: 1, lapFraction: 0, currentFuelLiters: 65,
            averageLitersPerLap: Burn, tankCapacityLiters: Capacity);

        Assert.Equal(strategy.AdditionalStops + 1, plan.Stops.Count);
    }

    [Fact]
    public void LongRace_PlansEveryStopAndFinishesOnTheFlagLap()
    {
        // 200 laps: five stints of a full tank and a short last one. The check that
        // matters is the tail - the final stop must take only what's needed, and
        // must be the last one.
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 200, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        var final = plan.Stops[^1];

        Assert.All(plan.Stops.Take(plan.Stops.Count - 1), stop =>
        {
            Assert.False(stop.IsFinal);
            Assert.Equal(Capacity, stop.FuelLiters, 3);
        });

        Assert.True(final.IsFinal);
        Assert.True(final.FuelLiters < Capacity);

        // The last fill covers exactly the laps left after it, plus the buffer.
        var lapsAfterFinal = 200 - final.OnLap;
        Assert.Equal(lapsAfterFinal * Burn + Burn * 0.5, final.FuelLiters, 3);
    }

    [Fact]
    public void EveryPlannedStintFitsInTheTank()
    {
        // The property behind the whole thing: no stint may ask the car to cover
        // more laps than a tankful of the measured burn actually does.
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 200, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        for (var i = 1; i < plan.Stops.Count; i++)
        {
            var stintLaps = plan.Stops[i].OnLap - plan.Stops[i - 1].OnLap;
            Assert.True(stintLaps * Burn <= Capacity);
        }
    }

    [Fact]
    public void SingleStopRace_HasNoPlanToDraw()
    {
        // One stop is already fully described by the pit window's closing lap and
        // the ADD figure. Drawing it a third time is noise.
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 30, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.Single(plan.Stops);
        Assert.False(plan.HasPlan);
    }

    [Fact]
    public void TankReachesTheFinish_HasNoPlan()
    {
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 10, willFinish: true),
            currentLap: 13,
            lapFraction: 0,
            currentFuelLiters: 45,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.Empty(plan.Stops);
        Assert.False(plan.HasPlan);
    }

    [Fact]
    public void NoBurnAverageYet_HasNoPlan()
    {
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 60, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: null,
            tankCapacityLiters: Capacity);

        Assert.False(plan.HasPlan);
    }

    [Fact]
    public void NoTankCapacity_HasNoPlan()
    {
        // Refuses everywhere the window refuses, because it is built on the window:
        // without a capacity there is no stint length to lay out.
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 60, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: 0);

        Assert.False(plan.HasPlan);
    }

    [Fact]
    public void NoRaceLengthKnown_HasNoPlan()
    {
        var plan = StintPlanner.Compute(
            FuelStrategy.Unknown,
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.False(plan.HasPlan);
    }

    [Fact]
    public void AbsurdRaceLength_StaysBounded()
    {
        // A timed-race estimate off a nonsense lap time could ask for thousands of
        // stops. The strip draws three of them either way; the guard is against
        // building the other nine hundred every frame.
        var plan = StintPlanner.Compute(
            Strategy(raceLaps: 100_000, willFinish: false),
            currentLap: 1,
            lapFraction: 0,
            currentFuelLiters: 65,
            averageLitersPerLap: Burn,
            tankCapacityLiters: Capacity);

        Assert.True(plan.Stops.Count <= 50);
    }

    [Fact]
    public void PlanHoldsStillAcrossALap()
    {
        // Same discipline as the window's closing edge: driving a lap off the tank
        // must not shuffle the stops, or the strip flickers once a lap.
        var atLine = StintPlanner.Compute(
            Strategy(raceLaps: 60, willFinish: false),
            currentLap: 4, lapFraction: 0, currentFuelLiters: 57.5,
            averageLitersPerLap: Burn, tankCapacityLiters: Capacity);

        var partWay = StintPlanner.Compute(
            Strategy(raceLaps: 60, willFinish: false),
            currentLap: 4, lapFraction: 0.7, currentFuelLiters: 57.5 - 0.7 * Burn,
            averageLitersPerLap: Burn, tankCapacityLiters: Capacity);

        Assert.Equal(
            atLine.Stops.Select(s => s.OnLap),
            partWay.Stops.Select(s => s.OnLap));
    }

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
