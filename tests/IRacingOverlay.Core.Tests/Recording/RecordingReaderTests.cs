using IRacingOverlay.Core.Recording;

namespace IRacingOverlay.Core.Tests.Recording;

public class RecordingReaderTests
{
    private static readonly string Header = RecordingSerializer.SerializeHeader(
        new RecordingHeader { SourceKind = "Live" });

    private static string Conn(double at, bool connected) =>
        RecordingSerializer.SerializeFrame(RecordedFrame.ForConnection(at, connected));

    [Fact]
    public void ReadHeader_ReturnsTheFirstLine()
    {
        var header = RecordingReader.ReadHeader([Header, Conn(0, true)]);

        Assert.NotNull(header);
        Assert.Equal("Live", header!.SourceKind);
    }

    [Fact]
    public void ReadHeader_EmptyRecording_IsNull()
    {
        Assert.Null(RecordingReader.ReadHeader([]));
    }

    [Fact]
    public void ReadFrames_SkipsTheHeaderLine()
    {
        var frames = RecordingReader.ReadFrames([Header, Conn(1, true), Conn(2, false)]).ToList();

        Assert.Equal(2, frames.Count);
        Assert.Equal(RecordedEventKind.Connection, frames[0].Kind);
        Assert.True(frames[0].Connected);
        Assert.False(frames[1].Connected);
    }

    [Fact]
    public void ReadFrames_PreservesOrder()
    {
        var frames = RecordingReader.ReadFrames([Header, Conn(1, true), Conn(2, false), Conn(3, true)]).ToList();

        Assert.Equal([1.0, 2.0, 3.0], frames.Select(f => f.OffsetSeconds));
    }

    [Fact]
    public void ReadFrames_SkipsTornAndBlankLines()
    {
        // A crash mid-write leaves half a line at the end; a blank line is harmless.
        // Neither should stop the good frames before them from being read.
        var torn = Conn(9, true);
        torn = torn[..(torn.Length / 2)];

        var frames = RecordingReader.ReadFrames([Header, Conn(1, true), "", Conn(2, false), torn]).ToList();

        Assert.Equal(2, frames.Count);
        Assert.Equal([1.0, 2.0], frames.Select(f => f.OffsetSeconds));
    }

    [Fact]
    public void ReadFrames_HeaderOnly_IsEmpty()
    {
        Assert.Empty(RecordingReader.ReadFrames([Header]));
    }
}
