using System.Text.Json;
using System.Text.Json.Serialization;

namespace IRacingOverlay.Core.Recording;

/// <summary>
/// The on-disk form of a recording: JSON Lines (JSONL). The first line is a
/// <see cref="RecordingHeader"/>; every line after it is one <see cref="RecordedFrame"/>.
///
/// JSONL is chosen deliberately over a single JSON document: each event is
/// flushed as its own line while the race runs, so a recording of a session that
/// crashed — or that the driver is still in — is every line written up to the
/// failure, no closing bracket required. A half-written final line is the only
/// casualty, and the reader skips it.
///
/// This type is pure: it turns one object into one line and back. The file I/O
/// (append, flush, path) lives in the Infrastructure recorder; the read loop that
/// tolerates a torn last line lives in whatever consumes a recording. Enums are
/// written as names so a recording reads without a decoder ring.
/// </summary>
public static class RecordingSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        // One object per physical line: indentation would break the format.
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string SerializeHeader(RecordingHeader header) =>
        JsonSerializer.Serialize(header, Options);

    public static string SerializeFrame(RecordedFrame frame) =>
        JsonSerializer.Serialize(frame, Options);

    /// <summary>Parses the header line, or null if it is missing or malformed.</summary>
    public static RecordingHeader? ParseHeader(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<RecordingHeader>(line, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Parses one frame line, or null if it is blank or malformed — the latter
    /// being the expected shape of the final line after a crash mid-write. Callers
    /// streaming a file should skip nulls rather than stop.
    /// </summary>
    public static RecordedFrame? ParseFrame(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<RecordedFrame>(line, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
