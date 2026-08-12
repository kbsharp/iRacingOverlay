namespace IRacingOverlay.Core.Recording;

/// <summary>
/// Reads a recording back from its JSONL lines: the first line is the header, the
/// rest are frames. Malformed or blank lines are skipped rather than fatal — the
/// expected shape of a recording whose final line was torn by a crash mid-write,
/// and cheap insurance against a hand-edited file.
///
/// Pure over an <see cref="IEnumerable{T}"/> of lines, so it is tested without
/// touching disk; a caller streams the file with <c>File.ReadLines</c> and the
/// frames come back lazily, one at a time, without loading the whole race into
/// memory.
/// </summary>
public static class RecordingReader
{
    /// <summary>Parses the header (the first line), or null if the recording is empty or its header is malformed.</summary>
    public static RecordingHeader? ReadHeader(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        foreach (var line in lines)
        {
            return RecordingSerializer.ParseHeader(line);
        }

        return null;
    }

    /// <summary>
    /// Streams the frames after the header, in file order, skipping any line that
    /// doesn't parse. The header line itself is skipped by position, so a header
    /// that happens to parse as a frame (it won't) can't leak in.
    /// </summary>
    public static IEnumerable<RecordedFrame> ReadFrames(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var isHeader = true;
        foreach (var line in lines)
        {
            if (isHeader)
            {
                isHeader = false;
                continue;
            }

            if (RecordingSerializer.ParseFrame(line) is { } frame)
            {
                yield return frame;
            }
        }
    }
}
