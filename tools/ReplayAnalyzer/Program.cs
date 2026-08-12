using System.Globalization;
using System.Text;
using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Rating;
using IRacingOverlay.Core.Recording;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Telemetry;

// Replays a captured race (tools ... --record) through the real Core calculators
// and writes a per-frame CSV plus a log of the moments worth looking at, so a
// calculation that misbehaves live can be reproduced and inspected offline.
//
// This is where a recording pays off: the iRating tracker is a stateful stream
// processor - sticky field, checkered capture, retirement ordering - whose bugs
// only appear across a particular sequence of frames. Feeding it the exact frames
// a real race produced is the only faithful way to see what it did.
//
//   dotnet run --project tools/ReplayAnalyzer -- <recording.jsonl> [--out report.csv]

var path = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
if (path is null || !File.Exists(path))
{
    Console.Error.WriteLine("usage: ReplayAnalyzer <recording.jsonl> [--out report.csv]");
    Console.Error.WriteLine(path is null ? "  no recording path given" : $"  no such file: {path}");
    return 1;
}

var outPath = OptionValue(args, "--out") ?? Path.ChangeExtension(path, ".csv");

var lines = File.ReadLines(path);
var header = RecordingReader.ReadHeader(lines);
Console.WriteLine($"Recording: {path}");
Console.WriteLine(header is null
    ? "  (no header - not a recording, or empty)"
    : $"  format v{header.FormatVersion}, {header.SourceKind} source, {header.AppVersion}, started {header.StartedAtUtc:u}");

var tracker = new IRatingTracker();
SessionMetadata? metadata = null;

var csv = new StringBuilder();
csv.AppendLine(string.Join(',',
    "offset_s", "session_num", "session_type", "lap", "player_on_track",
    "cars_in_world", "player_class_in_world",
    "irating_state", "irating_current", "irating_projected", "irating_delta",
    "irating_position", "irating_field_size"));

// State carried between frames so transitions can be called out.
var prevInWorld = new HashSet<int>();
var prevProjection = IRatingProjection.None;
var prevSessionNum = int.MinValue;
var frameCount = 0;
var telemetryCount = 0;
var events = new List<string>();

foreach (var frame in RecordingReader.ReadFrames(lines))
{
    frameCount++;

    switch (frame.Kind)
    {
        case RecordedEventKind.Session:
            metadata = frame.Session;
            break;

        case RecordedEventKind.Connection:
            events.Add($"{Time(frame.OffsetSeconds)}  connection {(frame.Connected == true ? "up" : "down")}");
            break;

        case RecordedEventKind.Error:
            events.Add($"{Time(frame.OffsetSeconds)}  source error: {frame.Error}");
            break;

        case RecordedEventKind.Telemetry when frame.Telemetry is { } snapshot:
            telemetryCount++;
            var projection = tracker.Update(snapshot, metadata);
            var playerClass = PlayerClass(metadata, snapshot.PlayerCarIdx);

            AppendRow(csv, frame.OffsetSeconds, snapshot, metadata, projection, playerClass);
            NoteEvents(events, frame.OffsetSeconds, snapshot, metadata, playerClass, projection,
                prevInWorld, ref prevProjection, ref prevSessionNum);
            break;
    }
}

File.WriteAllText(outPath, csv.ToString());

Console.WriteLine($"  {frameCount} frames ({telemetryCount} telemetry) -> {outPath}");
Console.WriteLine();
Console.WriteLine(events.Count == 0 ? "No events of interest." : $"Events of interest ({events.Count}):");
foreach (var line in events)
{
    Console.WriteLine("  " + line);
}

return 0;

static string? OptionValue(string[] args, string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string Time(double seconds) =>
    TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss\.f", CultureInfo.InvariantCulture);

static string? PlayerClass(SessionMetadata? metadata, int playerCarIdx) =>
    metadata is not null && metadata.DriversByCarIdx.TryGetValue(playerCarIdx, out var driver)
        ? driver.ClassShortName
        : null;

// The set of cars actually in the world this frame, optionally narrowed to one
// class - the population the iRating projection is priced against.
static HashSet<int> InWorld(TelemetrySnapshot snapshot, SessionMetadata? metadata, string? playerClass)
{
    var set = new HashSet<int>();
    foreach (var car in snapshot.Cars)
    {
        if (car.Surface == CarTrackSurface.NotInWorld)
        {
            continue;
        }

        if (playerClass is not null)
        {
            if (metadata is null
                || !metadata.DriversByCarIdx.TryGetValue(car.CarIdx, out var driver)
                || !string.Equals(driver.ClassShortName, playerClass, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
        }

        set.Add(car.CarIdx);
    }

    return set;
}

static void AppendRow(
    StringBuilder csv, double offset, TelemetrySnapshot snapshot, SessionMetadata? metadata,
    IRatingProjection projection, string? playerClass)
{
    var playerOnTrack = false;
    foreach (var car in snapshot.Cars)
    {
        if (car.CarIdx == snapshot.PlayerCarIdx)
        {
            playerOnTrack = car.Surface != CarTrackSurface.NotInWorld;
            break;
        }
    }

    var sessionType = SessionFormat.ResolveSessionType(metadata?.SessionTypesByNum, snapshot.SessionNum);

    csv.AppendLine(string.Join(',',
        F(offset),
        I(snapshot.SessionNum),
        sessionType,
        I(snapshot.Lap),
        playerOnTrack ? "1" : "0",
        I(InWorld(snapshot, metadata, playerClass: null).Count),
        I(InWorld(snapshot, metadata, playerClass).Count),
        projection.State.ToString(),
        I(projection.Current),
        I(projection.Projected),
        I(projection.Delta),
        I(projection.Position),
        I(projection.FieldSize)));
}

static void NoteEvents(
    List<string> events, double offset, TelemetrySnapshot snapshot, SessionMetadata? metadata,
    string? playerClass, IRatingProjection projection,
    HashSet<int> prevInWorld, ref IRatingProjection prevProjection, ref int prevSessionNum)
{
    if (snapshot.SessionNum != prevSessionNum)
    {
        events.Add($"{Time(offset)}  session {prevSessionNum} -> {snapshot.SessionNum}");
        prevSessionNum = snapshot.SessionNum;
    }

    // Cars leaving/joining the player's class - the churn the projection has to
    // hold steady against, and the prime suspect for iRating swings.
    var nowInWorld = InWorld(snapshot, metadata, playerClass);
    if (prevInWorld.Count > 0 || nowInWorld.Count > 0)
    {
        foreach (var left in prevInWorld.Except(nowInWorld))
        {
            events.Add($"{Time(offset)}  car {left} left the world (player class)");
        }

        foreach (var joined in nowInWorld.Except(prevInWorld))
        {
            events.Add($"{Time(offset)}  car {joined} entered the world (player class)");
        }
    }

    prevInWorld.Clear();
    prevInWorld.UnionWith(nowInWorld);

    if (projection.State != prevProjection.State)
    {
        events.Add($"{Time(offset)}  iRating projection {prevProjection.State} -> {projection.State}");
    }

    if (projection.FieldSize != prevProjection.FieldSize && projection.HasValue)
    {
        events.Add($"{Time(offset)}  iRating field {prevProjection.FieldSize} -> {projection.FieldSize} " +
                   $"(delta {Signed(prevProjection.Delta)} -> {Signed(projection.Delta)})");
    }
    else if (projection.HasValue && Math.Abs(projection.Delta - prevProjection.Delta) >= 5)
    {
        // A jump with no field change is the projection moving under the driver for
        // a reason that isn't someone leaving - worth a look on its own.
        events.Add($"{Time(offset)}  iRating delta jumped {Signed(prevProjection.Delta)} -> {Signed(projection.Delta)} " +
                   $"(pos {projection.Position}, field {projection.FieldSize})");
    }

    prevProjection = projection;
}

static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString(CultureInfo.InvariantCulture);

static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
