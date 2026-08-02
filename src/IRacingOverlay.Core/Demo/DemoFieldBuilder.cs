using System.Globalization;

namespace IRacingOverlay.Core.Demo;

/// <summary>
/// Lays out a whole simulated grid: takes a <see cref="RacePreset"/> and a target
/// size and returns the <see cref="DemoDriver"/> for every car - identity, class,
/// pace and starting track position.
///
/// This lives in Core, away from the simulated telemetry source, for the same
/// reason <see cref="DemoFieldPlanner"/> does: it is index arithmetic over a
/// fixed-size lookup table, which is precisely the shape of the one real bug
/// that has shipped from the demo source (a lookup indexed by the *current*
/// field size, which broke once the field had been shrunk below its initial
/// count and grown again). Being pure and total, it is unit-tested; the source
/// is left as timer, lock and event plumbing.
///
/// <para><b>Deterministic and stateless by design.</b> The result depends only on
/// (preset, count) - never on what the field was before - so growing and
/// shrinking the grid can't drift. The source rebuilds the whole field on every
/// change rather than mutating it, which is what makes that guarantee hold.</para>
/// </summary>
public static class DemoFieldBuilder
{
    /// <summary>Smallest grid the demo will build. Below three cars the relative
    /// widget has nothing to show either side of the player.</summary>
    public const int MinCarCount = 3;

    /// <summary>The player's lap time on the demo's deliberately compressed
    /// cadence - short laps so fuel and lap-time estimates appear in seconds
    /// rather than minutes. Every other car's pace is scaled from this.</summary>
    public const double PlayerLapSeconds = 15;

    /// <summary>Lap-fraction spacing between adjacent cars in the pack around the
    /// player. ~0.006 of a 3000 m lap = ~18 m per grid slot, so the nearest few
    /// land inside the radar's range.</summary>
    private const double PackGapLaps = 0.006;

    /// <summary>Where the pack is seeded on track. Several laps in, so lap
    /// counters and "laps completed" read plausibly from the first frame.</summary>
    private const double PackStartProgressLaps = 5.30;

    /// <summary>Driver names/numbers the field is drawn from, in order. Car 0 is
    /// always the player. Sized to a full 40-car grid, which is what caps
    /// <see cref="MaxCarCount"/>.</summary>
    private static readonly (string Name, string Number)[] RosterPool =
    [
        ("K. Bevan", "23"), ("T. Ridley", "7"), ("S. Okafor", "88"), ("L. Fontaine", "4"),
        ("R. Tanaka", "51"), ("D. Whitmore", "12"), ("K. Larsen", "31"), ("P. Moreau", "9"),
        ("C. Ibarra", "77"), ("A. Novak", "14"), ("E. Duarte", "22"), ("H. Kessler", "35"),
        ("N. Osei", "41"), ("V. Petrov", "56"), ("F. Laurent", "63"), ("Y. Takahashi", "70"),
        ("C. Bianchi", "82"), ("M. Alvarez", "91"), ("S. Lindqvist", "3"), ("D. Kowalski", "18"),
        ("G. Rossi", "5"), ("O. Bergström", "16"), ("T. Nguyen", "27"), ("J. Fischer", "33"),
        ("W. Park", "44"), ("L. Costa", "52"), ("B. Andersen", "61"), ("R. Haas", "68"),
        ("K. Yamamoto", "74"), ("Z. Popov", "80"), ("N. Dubois", "86"), ("A. Silva", "92"),
        ("M. Weber", "6"), ("E. Johansson", "19"), ("D. Marchetti", "28"), ("P. Sørensen", "36"),
        ("H. Meyer", "47"), ("F. Romano", "53"), ("C. Nielsen", "66"), ("V. Ivanov", "75"),
    ];

    /// <summary>Largest grid the demo will build - one car per roster entry, so a
    /// car never has to share a name or number.</summary>
    public static int MaxCarCount => RosterPool.Length;

    /// <summary>
    /// Builds the field for <paramref name="preset"/> at
    /// <paramref name="carCount"/> cars, <b>clamped</b> to
    /// [<see cref="MinCarCount"/>, <see cref="MaxCarCount"/>] rather than
    /// throwing - the dev panel's add/remove buttons ask for one more or one
    /// fewer without knowing where the ends are.
    /// </summary>
    public static IReadOnlyList<DemoDriver> Build(RacePreset preset, int carCount)
    {
        ArgumentNullException.ThrowIfNull(preset);

        carCount = Math.Clamp(carCount, MinCarCount, MaxCarCount);

        var classByCar = DemoFieldPlanner.PlanClassByCar(preset, carCount);
        var playerClassLap = preset.Classes[preset.PlayerClassIndex].BaseLapSeconds;

        var field = new List<DemoDriver>(carCount);
        for (var carIdx = 0; carIdx < carCount; carIdx++)
        {
            var classIndex = classByCar[carIdx];
            var (name, number) = RosterPool[carIdx];

            field.Add(new DemoDriver(
                carIdx,
                name,
                number,
                IRating(carIdx),
                License(carIdx),
                classIndex,
                LapSeconds(preset, classIndex, playerClassLap, carIdx),
                StartProgressLaps(carIdx),
                InPits: carIdx == carCount - 1 && carCount > MinCarCount));
        }

        return field;
    }

    private static int IRating(int carIdx) => 1400 + carIdx * 173 % 2600;

    /// <summary>A spread of licence classes and values across the field. Formatted
    /// invariantly - a comma-decimal locale would otherwise render "B 2,74", which
    /// <c>RatingFormat.ParseLicenseTier</c> reads differently from the live sim's
    /// own always-invariant <c>LicString</c>.</summary>
    private static string License(int carIdx)
    {
        var letter = "ABCD"[carIdx % 4];
        var value = 2.0 + carIdx * 0.37 % 3.0;
        return string.Create(CultureInfo.InvariantCulture, $"{letter} {value:0.00}");
    }

    /// <summary>Keeps the demo's short cadence laps, scaled by the class's relative
    /// pace so a faster class visibly laps a slower one, with a little per-car
    /// jitter so no two cars in a class are metronomes.</summary>
    private static double LapSeconds(RacePreset preset, int classIndex, double playerClassLap, int carIdx)
    {
        var paceFactor = preset.Classes[classIndex].BaseLapSeconds / playerClassLap;
        var jitter = 1.0 + 0.02 * ((carIdx % 5) - 2);
        return PlayerLapSeconds * paceFactor * jitter;
    }

    /// <summary>
    /// Seats the field in a tight pack straddling the player (car 0), alternating
    /// ahead/behind, so the relative and radar widgets show a believable battle.
    /// Cars 1 and 2 are then shoved a full lap ahead / behind to keep the
    /// relative's lap-up and lap-down states alive (a car a lap away correctly
    /// falls off the radar) - those, plus the pitted car, are the three showcase
    /// states every widget relies on.
    /// </summary>
    private static double StartProgressLaps(int carIdx)
    {
        var rank = (carIdx + 1) / 2;
        var placeAhead = carIdx % 2 == 1;
        var progress = PackStartProgressLaps + (placeAhead ? 1 : -1) * rank * PackGapLaps;

        return carIdx switch
        {
            1 => progress + 1.0,
            // Floored so a small grid can't seed a car at a negative lap count.
            2 => Math.Max(0.2, progress - 1.0),
            _ => progress,
        };
    }
}
