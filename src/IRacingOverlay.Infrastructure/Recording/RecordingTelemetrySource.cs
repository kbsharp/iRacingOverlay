using System.Diagnostics;
using IRacingOverlay.Core.Recording;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Infrastructure.Recording;

/// <summary>
/// An <see cref="ITelemetrySource"/> that wraps another and writes every event it
/// sees to a JSONL recording (see <see cref="RecordingSerializer"/>), while
/// forwarding the events on unchanged. Drop it around the live source and the
/// overlay behaves exactly as before, but the session is captured for replay.
///
/// Each event is recorded <i>before</i> it is forwarded, so a downstream fault in
/// the app can't lose the frame that caused it. Writes are serialized under a lock
/// (the inner source raises on background threads) and flushed per line, so a
/// recording of a session that crashed is intact up to the last completed line.
///
/// This is I/O glue and has no unit tests; the format it writes is tested in
/// <c>Core.Recording</c>, and the threading is the same shape the demo soak
/// exercises. The caller owns the <see cref="TextWriter"/>'s destination (a file,
/// a buffer) and its lifetime is handed to this source, which disposes it.
/// </summary>
public sealed class RecordingTelemetrySource : ITelemetrySource
{
    private readonly ITelemetrySource _inner;
    private readonly TextWriter _writer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _writeLock = new();
    private bool _writeFailed;

    public event EventHandler<TelemetrySnapshot>? TelemetryReceived;
    public event EventHandler<SessionMetadata>? SessionMetadataReceived;
    public event EventHandler<bool>? ConnectionChanged;
    public event EventHandler<Exception>? ErrorOccurred;

    public RecordingTelemetrySource(ITelemetrySource inner, TextWriter writer, RecordingHeader header)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));

        Write(RecordingSerializer.SerializeHeader(header));

        _inner.TelemetryReceived += OnTelemetry;
        _inner.SessionMetadataReceived += OnSession;
        _inner.ConnectionChanged += OnConnection;
        _inner.ErrorOccurred += OnError;
    }

    public void Start() => _inner.Start();

    public void Stop() => _inner.Stop();

    public void SetRefreshRateHz(int hz) => _inner.SetRefreshRateHz(hz);

    private void OnTelemetry(object? sender, TelemetrySnapshot snapshot)
    {
        Record(RecordedFrame.ForTelemetry(_clock.Elapsed.TotalSeconds, snapshot));
        TelemetryReceived?.Invoke(this, snapshot);
    }

    private void OnSession(object? sender, SessionMetadata metadata)
    {
        Record(RecordedFrame.ForSession(_clock.Elapsed.TotalSeconds, metadata));
        SessionMetadataReceived?.Invoke(this, metadata);
    }

    private void OnConnection(object? sender, bool connected)
    {
        Record(RecordedFrame.ForConnection(_clock.Elapsed.TotalSeconds, connected));
        ConnectionChanged?.Invoke(this, connected);
    }

    private void OnError(object? sender, Exception exception)
    {
        Record(RecordedFrame.ForError(_clock.Elapsed.TotalSeconds, exception.Message));
        ErrorOccurred?.Invoke(this, exception);
    }

    private void Record(RecordedFrame frame) => Write(RecordingSerializer.SerializeFrame(frame));

    private void Write(string line)
    {
        lock (_writeLock)
        {
            if (_writeFailed)
            {
                return;
            }

            try
            {
                _writer.WriteLine(line);
                _writer.Flush();
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                // The disk went away or the writer was disposed under us. Stop trying
                // rather than raise on every subsequent frame, and surface it once so
                // a broken recording isn't mistaken for a running one.
                _writeFailed = true;
                ErrorOccurred?.Invoke(this, ex);
            }
        }
    }

    public void Dispose()
    {
        _inner.TelemetryReceived -= OnTelemetry;
        _inner.SessionMetadataReceived -= OnSession;
        _inner.ConnectionChanged -= OnConnection;
        _inner.ErrorOccurred -= OnError;
        _inner.Dispose();

        lock (_writeLock)
        {
            _writer.Dispose();
        }
    }
}
