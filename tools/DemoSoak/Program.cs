using System.Diagnostics;
using IRacingOverlay.Infrastructure.Telemetry;

// Soak test for SimulatedTelemetrySource.
//
// The demo source's grid layout lives in Core.Demo and is unit-tested there. What
// is left in the source - the Timer callback, the _gate/_tickGate locking, the
// event plumbing - can't be lifted out, and the testing convention keeps
// Infrastructure out of the test projects. This is how that remainder gets
// checked: drive the dev controls from several threads at once, the way the dev
// panel does from the UI thread while the timer thread reads the same state, and
// assert the invariants on every snapshot that comes back.
//
// A real IndexOutOfRangeException once shipped out of this file and took the whole
// app down silently. The drain-to-floor-then-regrow loop below is the exact shape
// that triggered it.

var seconds = 6.0;
var seed = 1234;

for (var i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--seconds" && double.TryParse(args[i + 1], out var parsedSeconds))
    {
        seconds = parsedSeconds;
    }
    else if (args[i] == "--seed" && int.TryParse(args[i + 1], out var parsedSeed))
    {
        seed = parsedSeed;
    }
}

var source = new SimulatedTelemetrySource();

var snapshots = 0L;
var metadataCount = 0L;
var errors = new List<Exception>();
var violations = new List<string>();
var fieldSizes = new HashSet<int>();
var presets = new HashSet<string>();

source.ErrorOccurred += (_, exception) =>
{
    lock (errors)
    {
        errors.Add(exception);
    }
};

source.SessionMetadataReceived += (_, _) => Interlocked.Increment(ref metadataCount);

source.TelemetryReceived += (_, snapshot) =>
{
    Interlocked.Increment(ref snapshots);

    void Fail(string reason)
    {
        lock (violations)
        {
            if (!violations.Contains(reason))
            {
                violations.Add(reason);
            }
        }
    }

    var cars = snapshot.Cars;
    lock (fieldSizes)
    {
        fieldSizes.Add(cars.Count);
    }

    if (cars.Count == 0)
    {
        Fail("a snapshot arrived with an empty field");
        return;
    }

    // The source sizes a per-car array by field count and indexes it by CarIdx,
    // so a gap or a duplicate here is an IndexOutOfRangeException waiting.
    var indices = cars.Select(car => car.CarIdx).ToList();
    if (indices.Distinct().Count() != indices.Count)
    {
        Fail("duplicate CarIdx within one snapshot");
    }

    if (indices.Any(index => index < 0 || index >= cars.Count))
    {
        Fail("CarIdx outside the field bounds");
    }

    if (cars.All(car => car.CarIdx != snapshot.PlayerCarIdx))
    {
        Fail("the player is missing from the field");
    }

    if (cars.Any(car => float.IsNaN(car.LapDistPct) || car.LapDistPct is < 0 or > 1))
    {
        Fail("LapDistPct outside 0..1");
    }

    if (cars.Any(car => car.Lap < 0))
    {
        Fail("negative lap number");
    }

    if (cars.Any(car => float.IsNaN(car.F2TimeSeconds) || car.F2TimeSeconds < 0))
    {
        Fail("negative or NaN F2Time");
    }

    if (cars.Any(car => car.Position < 1 || car.ClassPosition < 1))
    {
        Fail("a position below P1");
    }

    if (cars.Count(car => car.Position == 1) != 1)
    {
        Fail("not exactly one car in P1");
    }

    if (float.IsNaN(snapshot.FuelLevelLiters) || snapshot.FuelLevelLiters < 0)
    {
        Fail("negative or NaN fuel level");
    }
};

Console.WriteLine($"Soaking the demo source for {seconds:0.#}s (seed {seed})...");
source.Start();

var deadline = Stopwatch.StartNew();
var random = new Random(seed);
var threads = new List<Thread>();

// Three threads racing the same controls the dev panel drives from the UI thread.
for (var t = 0; t < 3; t++)
{
    var threadSeed = random.Next();
    threads.Add(new Thread(() =>
    {
        var rng = new Random(threadSeed);
        while (deadline.Elapsed.TotalSeconds < seconds)
        {
            switch (rng.Next(11))
            {
                case 0: source.AddCar(); break;
                case 1: source.RemoveCar(); break;
                case 2:
                    var preset = source.CycleRaceType();
                    lock (presets)
                    {
                        presets.Add(preset);
                    }

                    break;
                case 3: source.CycleWetness(); break;
                case 4: source.CycleFlag(); break;
                case 5: source.CycleSessionType(); break;
                case 6: source.CycleCarLeftRight(); break;
                case 7: source.TogglePlayerPit(); break;
                case 8: source.AdjustFuel((float)(rng.NextDouble() * 20 - 10)); break;
                case 9: source.SetRefreshRateHz(rng.Next(2) == 0 ? 30 : 60); break;
                default: source.AddIncident(); break;
            }
        }
    }));
}

// Drain the field to the floor and grow it back past where it started - the exact
// sequence that broke the old incremental roster indexing.
threads.Add(new Thread(() =>
{
    while (deadline.Elapsed.TotalSeconds < seconds)
    {
        while (source.RemoveCar())
        {
        }

        while (source.AddCar())
        {
        }
    }
}));

foreach (var thread in threads)
{
    thread.Start();
}

foreach (var thread in threads)
{
    thread.Join();
}

// Let the last few ticks land before tearing the timer down.
Thread.Sleep(200);
source.Stop();

Console.WriteLine();
Console.WriteLine($"  snapshots delivered : {Interlocked.Read(ref snapshots)}");
Console.WriteLine($"  metadata broadcasts : {Interlocked.Read(ref metadataCount)}");
Console.WriteLine($"  field sizes covered : {fieldSizes.Count} distinct ({fieldSizes.Min()}..{fieldSizes.Max()})");
Console.WriteLine($"  race types covered  : {presets.Count}");
Console.WriteLine($"  reported errors     : {errors.Count}");

foreach (var exception in errors.Take(5))
{
    Console.WriteLine($"      {exception.GetType().Name}: {exception.Message}");
}

Console.WriteLine($"  invariant failures  : {violations.Count}");
foreach (var violation in violations)
{
    Console.WriteLine($"      {violation}");
}

Console.WriteLine();

if (errors.Count == 0 && violations.Count == 0 && Interlocked.Read(ref snapshots) > 0)
{
    Console.WriteLine("PASS");
    return 0;
}

Console.WriteLine("FAIL");
return 1;
