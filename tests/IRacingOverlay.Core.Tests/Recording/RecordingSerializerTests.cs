using IRacingOverlay.Core.Recording;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Tests.Recording;

public class RecordingSerializerTests
{
    private static TelemetrySnapshot Snapshot() => new()
    {
        SessionTimeSeconds = 123.5,
        SessionNum = 2,
        SessionTimeRemainSeconds = 3600,
        SessionLapsRemain = 12,
        Lap = 5,
        FuelLevelLiters = 42.5f,
        SpeedMetersPerSecond = 61.3f,
        Gear = 4,
        IsOnTrack = true,
        PlayerCarIdx = 7,
        AirTempC = 24.5f,
        TrackTempC = 31.2f,
        Wetness = TrackWetness.Dry,
        BrakeBiasPct = 54.5f,
        IncidentCount = 4,
        Flags = SessionFlags.Green | SessionFlags.OneLapToGreen,
        CarLeftRight = CarLeftRight.CarLeft,
        PlayerYawRad = 1.23f,
        LapDeltaToBestSeconds = -0.42,
        LapDeltaToBestValid = true,
        Cars =
        [
            new CarTelemetry(7, 5, 0.42f, 12.3f, false, CarTrackSurface.OnTrack, 3, 2, 5, 88.1f, 88.4f, 0.0f),
            new CarTelemetry(9, 5, 0.10f, 3.1f, true, CarTrackSurface.InPitStall, 6, 4, 4, 89.0f, 89.9f, 12.5f),
        ],
    };

    private static SessionMetadata Metadata() => new(
        new Dictionary<int, RosterDriver>
        {
            [7] = new(7, "Ada Lovelace", "24", 3421, "A 3.50", 88.0f, "GT3", "0xff0000", "mercedesamggt3"),
            [9] = new(9, "Alan Turing", "42", 1899, "B 2.10", 88.0f, "GT3", "0x00ff00"),
        },
        new Dictionary<int, string> { [2] = "Race" },
        PlayerSetupName: "MyBaseline",
        PlayerSetupIsModified: true,
        TrackLengthMeters: 5891,
        IncidentLimit: 17,
        SessionLapsByNum: new Dictionary<int, int> { [2] = 40 },
        TankCapacityLiters: 105.0,
        SectorStartPcts: new List<double> { 0.0, 0.33, 0.66 });

    [Fact]
    public void Telemetry_RoundTrips_EveryField()
    {
        var frame = RecordedFrame.ForTelemetry(1.5, Snapshot());

        var line = RecordingSerializer.SerializeFrame(frame);
        var restored = RecordingSerializer.ParseFrame(line);

        Assert.NotNull(restored);
        Assert.Equal(RecordedEventKind.Telemetry, restored!.Kind);
        Assert.Equal(1.5, restored.OffsetSeconds);
        // Records compare their Cars list by reference, so equality on the whole
        // snapshot is no proof of fidelity; re-serializing the parsed frame and
        // matching the wire form is — it exercises every field through the codec.
        Assert.Equal(line, RecordingSerializer.SerializeFrame(restored));
        // And spot-check the fields the calculators actually read off a car.
        Assert.Equal(2, restored.Telemetry!.Cars.Count);
        Assert.Equal(CarTrackSurface.InPitStall, restored.Telemetry.Cars[1].Surface);
        Assert.Equal(9, restored.Telemetry.Cars[1].CarIdx);
    }

    [Fact]
    public void Session_RoundTrips_RosterAndDictionaries()
    {
        var frame = RecordedFrame.ForSession(2.0, Metadata());

        var line = RecordingSerializer.SerializeFrame(frame);
        var restored = RecordingSerializer.ParseFrame(line);

        Assert.NotNull(restored);
        Assert.Equal(RecordedEventKind.Session, restored!.Kind);
        Assert.Equal(line, RecordingSerializer.SerializeFrame(restored));
        // The roster's int-keyed dictionary and the nested records must survive
        // intact: this is exactly the shape the iRating tracker reads a driver's
        // rating and class off, and the leaving-the-race bug lives right here.
        Assert.Equal(3421, restored.Session!.DriversByCarIdx[7].IRating);
        Assert.Equal("GT3", restored.Session.DriversByCarIdx[9].ClassShortName);
        Assert.Equal(40, restored.Session.LapsForSession(2));
    }

    [Fact]
    public void Connection_RoundTrips()
    {
        var restored = RecordingSerializer.ParseFrame(
            RecordingSerializer.SerializeFrame(RecordedFrame.ForConnection(0.0, connected: true)));

        Assert.NotNull(restored);
        Assert.Equal(RecordedEventKind.Connection, restored!.Kind);
        Assert.True(restored.Connected);
    }

    [Fact]
    public void Error_RoundTrips_TheMessage()
    {
        var restored = RecordingSerializer.ParseFrame(
            RecordingSerializer.SerializeFrame(RecordedFrame.ForError(9.0, "boom")));

        Assert.NotNull(restored);
        Assert.Equal(RecordedEventKind.Error, restored!.Kind);
        Assert.Equal("boom", restored.Error);
    }

    [Fact]
    public void Header_RoundTrips_AndKeepsVersion()
    {
        var header = new RecordingHeader
        {
            AppVersion = "0.12.0",
            SourceKind = "Live",
            StartedAtUtc = new DateTimeOffset(2026, 8, 12, 10, 0, 0, TimeSpan.Zero),
        };

        var restored = RecordingSerializer.ParseHeader(RecordingSerializer.SerializeHeader(header));

        Assert.NotNull(restored);
        Assert.Equal(RecordingHeader.CurrentFormatVersion, restored!.FormatVersion);
        Assert.Equal("0.12.0", restored.AppVersion);
        Assert.Equal("Live", restored.SourceKind);
        Assert.Equal(header.StartedAtUtc, restored.StartedAtUtc);
    }

    [Fact]
    public void SerializeFrame_IsOneLine()
    {
        // The JSONL contract: one event per physical line, or the append-per-frame
        // write and the torn-last-line recovery both break.
        var line = RecordingSerializer.SerializeFrame(RecordedFrame.ForTelemetry(0, Snapshot()));

        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain('\r', line);
    }

    [Fact]
    public void Enums_AreWrittenAsNames()
    {
        // Readability is a feature here: a recording should be greppable without a
        // decoder. Flags combine as a comma-joined name list and still round-trip.
        var line = RecordingSerializer.SerializeFrame(RecordedFrame.ForTelemetry(0, Snapshot()));

        Assert.Contains("OnTrack", line);
        Assert.Contains("Green", line);
    }

    [Fact]
    public void ParseFrame_TornLine_ReturnsNull()
    {
        // The final line after a crash mid-write is expected to be half a JSON object.
        var full = RecordingSerializer.SerializeFrame(RecordedFrame.ForTelemetry(0, Snapshot()));
        var torn = full[..(full.Length / 2)];

        Assert.Null(RecordingSerializer.ParseFrame(torn));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseFrame_BlankLine_ReturnsNull(string? line)
    {
        Assert.Null(RecordingSerializer.ParseFrame(line));
    }
}
