using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Recording;

/// <summary>Which of the source's events a recorded line captured.</summary>
public enum RecordedEventKind
{
    /// <summary>A <see cref="ITelemetrySource.ConnectionChanged"/> event; read <see cref="RecordedFrame.Connected"/>.</summary>
    Connection,

    /// <summary>A <see cref="ITelemetrySource.SessionMetadataReceived"/> event; read <see cref="RecordedFrame.Session"/>.</summary>
    Session,

    /// <summary>A <see cref="ITelemetrySource.TelemetryReceived"/> event; read <see cref="RecordedFrame.Telemetry"/>.</summary>
    Telemetry,

    /// <summary>An <see cref="ITelemetrySource.ErrorOccurred"/> event; read <see cref="RecordedFrame.Error"/>.</summary>
    Error,
}

/// <summary>
/// One captured event from an <see cref="ITelemetrySource"/>, tagged with the
/// wall-clock offset from the start of the recording so a replay can honour the
/// original timing. Exactly one payload field is set, per <see cref="Kind"/>.
///
/// This is a faithful capture of the domain records the source emitted — no
/// derived values — so replaying a recording feeds the calculators byte-for-byte
/// what a live race did. See <see cref="RecordingSerializer"/> for the on-disk form.
/// </summary>
public sealed record RecordedFrame
{
    /// <summary>Seconds since the recording's first captured event.</summary>
    public required double OffsetSeconds { get; init; }

    public required RecordedEventKind Kind { get; init; }

    /// <summary>Set for <see cref="RecordedEventKind.Connection"/>: true when the sim started broadcasting.</summary>
    public bool? Connected { get; init; }

    /// <summary>Set for <see cref="RecordedEventKind.Session"/>.</summary>
    public SessionMetadata? Session { get; init; }

    /// <summary>Set for <see cref="RecordedEventKind.Telemetry"/>.</summary>
    public TelemetrySnapshot? Telemetry { get; init; }

    /// <summary>Set for <see cref="RecordedEventKind.Error"/>: the exception's message.</summary>
    public string? Error { get; init; }

    public static RecordedFrame ForConnection(double offsetSeconds, bool connected) =>
        new() { OffsetSeconds = offsetSeconds, Kind = RecordedEventKind.Connection, Connected = connected };

    public static RecordedFrame ForSession(double offsetSeconds, SessionMetadata session) =>
        new() { OffsetSeconds = offsetSeconds, Kind = RecordedEventKind.Session, Session = session };

    public static RecordedFrame ForTelemetry(double offsetSeconds, TelemetrySnapshot telemetry) =>
        new() { OffsetSeconds = offsetSeconds, Kind = RecordedEventKind.Telemetry, Telemetry = telemetry };

    public static RecordedFrame ForError(double offsetSeconds, string error) =>
        new() { OffsetSeconds = offsetSeconds, Kind = RecordedEventKind.Error, Error = error };
}

/// <summary>
/// The first line of a recording: format version and provenance. Kept separate
/// from <see cref="RecordedFrame"/> so a reader can vet a file before streaming
/// megabytes of frames, and so the format can evolve without touching the frames.
/// </summary>
public sealed record RecordingHeader
{
    /// <summary>Bumped when the frame shape changes incompatibly.</summary>
    public const int CurrentFormatVersion = 1;

    public int FormatVersion { get; init; } = CurrentFormatVersion;

    /// <summary>The overlay build that produced the recording, for reproducing a report against the right code.</summary>
    public string? AppVersion { get; init; }

    /// <summary>Whether the capture came from the live sim or the <c>--demo</c> source.</summary>
    public string? SourceKind { get; init; }

    public DateTimeOffset StartedAtUtc { get; init; }
}
