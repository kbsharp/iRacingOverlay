using IRacingOverlay.Core.Demo;

namespace IRacingOverlay.Core.Tests.Demo;

/// <summary>
/// The demo grid layout: index arithmetic over a fixed-size roster, which is the
/// shape of the one real bug that has shipped out of the simulated telemetry
/// source. These are the tests that used to be a throwaway console harness.
/// </summary>
public class DemoFieldBuilderTests
{
    private static readonly RaceClass A = new("A", "FF0000", 100.0);
    private static readonly RaceClass B = new("B", "00FF00", 105.0);
    private static readonly RaceClass C = new("C", "0000FF", 110.0);

    private static readonly RacePreset Solo =
        new("Solo", [A], [1], playerClassIndex: 0, defaultCarCount: 20);

    private static readonly RacePreset Multi =
        new("Multi", [A, B, C], [5, 6, 13], playerClassIndex: 2, defaultCarCount: 24);

    /// <summary>Every preset the dev panel can actually select, plus two synthetic
    /// shapes - so the sweeps below cover what ships as well as the edges.</summary>
    public static TheoryData<RacePreset> AllPresets()
    {
        var data = new TheoryData<RacePreset> { Solo, Multi };
        foreach (var preset in RacePresets.All)
        {
            data.Add(preset);
        }

        return data;
    }

    private static IEnumerable<int> EveryFieldSize()
        => Enumerable.Range(DemoFieldBuilder.MinCarCount, DemoFieldBuilder.MaxCarCount - DemoFieldBuilder.MinCarCount + 1);

    // ---- The historical bug ------------------------------------------------
    //
    // AddCar() once indexed a lookup array by the *current* field size, so the
    // grid silently depended on what it had been before. It only broke after
    // RemoveCar() had shrunk the field below its initial count and it was grown
    // again - which is why a plain "build 40 cars" test would have missed it.

    [Fact]
    public void Build_IsIndependentOfPreviousFieldSizes()
    {
        var fresh = DemoFieldBuilder.Build(Multi, 24);

        // Walk the field down to the floor and back up past where it started,
        // the exact sequence the dev panel's remove/add buttons produce.
        for (var count = 24; count >= DemoFieldBuilder.MinCarCount; count--)
        {
            DemoFieldBuilder.Build(Multi, count);
        }

        for (var count = DemoFieldBuilder.MinCarCount; count <= DemoFieldBuilder.MaxCarCount; count++)
        {
            DemoFieldBuilder.Build(Multi, count);
        }

        Assert.Equal(fresh, DemoFieldBuilder.Build(Multi, 24));
    }

    [Fact]
    public void Build_ShrinkToTheFloorThenGrowPastTheOriginal_StaysValid()
    {
        foreach (var count in new[] { 24, 12, 3, 4, 25, 40 })
        {
            var field = DemoFieldBuilder.Build(Multi, count);

            Assert.Equal(count, field.Count);
            AssertWellFormed(field, Multi);
        }
    }

    // ---- Invariants the simulated source depends on ------------------------

    /// <summary>The source sizes a per-car array by field count and indexes it by
    /// <c>CarIdx</c>, so a gap or a duplicate is an IndexOutOfRange waiting to
    /// happen.</summary>
    [Theory]
    [MemberData(nameof(AllPresets))]
    public void Build_EveryFieldSize_ProducesAWellFormedGrid(RacePreset preset)
    {
        foreach (var count in EveryFieldSize())
        {
            var field = DemoFieldBuilder.Build(preset, count);

            Assert.Equal(count, field.Count);
            AssertWellFormed(field, preset);
        }
    }

    [Theory]
    [MemberData(nameof(AllPresets))]
    public void Build_CarZero_IsAlwaysInThePlayersClass(RacePreset preset)
    {
        foreach (var count in EveryFieldSize())
        {
            Assert.Equal(preset.PlayerClassIndex, DemoFieldBuilder.Build(preset, count)[0].ClassIndex);
        }
    }

    /// <summary>The source divides session time by this to get lap progress.</summary>
    [Theory]
    [MemberData(nameof(AllPresets))]
    public void Build_LapSeconds_AreAlwaysPositive(RacePreset preset)
    {
        foreach (var driver in DemoFieldBuilder.Build(preset, DemoFieldBuilder.MaxCarCount))
        {
            Assert.True(driver.LapSeconds > 0, $"car {driver.CarIdx} lapped in {driver.LapSeconds}s");
        }
    }

    /// <summary>Progress feeds a lap counter, so a negative would show "lap -1".</summary>
    [Theory]
    [MemberData(nameof(AllPresets))]
    public void Build_StartProgress_IsNeverNegative(RacePreset preset)
    {
        foreach (var count in EveryFieldSize())
        {
            foreach (var driver in DemoFieldBuilder.Build(preset, count))
            {
                Assert.True(driver.StartProgressLaps >= 0, $"car {driver.CarIdx} at {driver.StartProgressLaps}");
            }
        }
    }

    // ---- Bounds ------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-5)]
    [InlineData(int.MinValue)]
    public void Build_BelowTheMinimum_ClampsUp(int requested)
        => Assert.Equal(DemoFieldBuilder.MinCarCount, DemoFieldBuilder.Build(Multi, requested).Count);

    [Theory]
    [InlineData(41)]
    [InlineData(500)]
    [InlineData(int.MaxValue)]
    public void Build_AboveTheMaximum_ClampsDown(int requested)
        => Assert.Equal(DemoFieldBuilder.MaxCarCount, DemoFieldBuilder.Build(Multi, requested).Count);

    [Fact]
    public void Build_NullPreset_Throws()
        => Assert.Throws<ArgumentNullException>(() => DemoFieldBuilder.Build(null!, 10));

    // ---- Showcase states the widgets rely on -------------------------------

    [Fact]
    public void Build_ParksExactlyOneCarInThePits_OnceTheFieldClearsTheFloor()
    {
        var field = DemoFieldBuilder.Build(Multi, 20);

        var pitted = field.Where(d => d.InPits).ToList();
        Assert.Single(pitted);
        Assert.Equal(field.Count - 1, pitted[0].CarIdx);
    }

    /// <summary>At the floor every car is a showcase row already; parking one would
    /// leave the relative with nothing either side of the player.</summary>
    [Fact]
    public void Build_AtTheMinimumField_ParksNobodyInThePits()
        => Assert.DoesNotContain(
            DemoFieldBuilder.Build(Multi, DemoFieldBuilder.MinCarCount),
            d => d.InPits);

    [Fact]
    public void Build_SeedsACarALapAheadAndALapBehind()
    {
        var field = DemoFieldBuilder.Build(Solo, 20);

        // Car 1 is shoved a lap up and car 2 a lap down, so the relative always
        // has a lap-ahead and a lap-behind row to colour.
        Assert.True(field[1].StartProgressLaps > field[0].StartProgressLaps + 0.9);
        Assert.True(field[2].StartProgressLaps < field[0].StartProgressLaps - 0.9);
    }

    [Fact]
    public void Build_SeatsTheRestOfThePackTightlyAroundThePlayer()
    {
        var field = DemoFieldBuilder.Build(Solo, 20);

        // Everyone bar the two lapped showcase cars sits within a fraction of a
        // lap of the player, which is what puts them on the radar.
        foreach (var driver in field.Where(d => d.CarIdx > 2))
        {
            Assert.True(
                Math.Abs(driver.StartProgressLaps - field[0].StartProgressLaps) < 0.5,
                $"car {driver.CarIdx} is {driver.StartProgressLaps - field[0].StartProgressLaps} laps away");
        }
    }

    // ---- Identity ----------------------------------------------------------

    /// <summary>Licences are parsed by leading letter and read back as a number, so
    /// a comma-decimal locale must not leak into the string.</summary>
    [Fact]
    public void Build_FormatsLicencesInvariantly()
    {
        foreach (var driver in DemoFieldBuilder.Build(Multi, DemoFieldBuilder.MaxCarCount))
        {
            Assert.Matches(@"^[ABCD] \d\.\d{2}$", driver.License);
        }
    }

    [Fact]
    public void Build_GivesEveryCarAPlausibleIRating()
    {
        foreach (var driver in DemoFieldBuilder.Build(Multi, DemoFieldBuilder.MaxCarCount))
        {
            Assert.InRange(driver.IRating, 1, 20_000);
        }
    }

    private static void AssertWellFormed(IReadOnlyList<DemoDriver> field, RacePreset preset)
    {
        // Contiguous from zero: the source indexes per-car arrays by CarIdx.
        Assert.Equal(Enumerable.Range(0, field.Count), field.Select(d => d.CarIdx));

        // A name or number shared by two cars would make the standings ambiguous.
        Assert.Equal(field.Count, field.Select(d => d.Name).Distinct().Count());
        Assert.Equal(field.Count, field.Select(d => d.Number).Distinct().Count());

        foreach (var driver in field)
        {
            Assert.InRange(driver.ClassIndex, 0, preset.Classes.Count - 1);
            Assert.False(string.IsNullOrWhiteSpace(driver.Name));
            Assert.False(string.IsNullOrWhiteSpace(driver.Number));
        }
    }
}
