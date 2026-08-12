using System.IO;
using System.Reflection;
using IRacingOverlay.Core.Recording;
using IRacingOverlay.Core.Settings;
using IRacingOverlay.Core.Telemetry;
using IRacingOverlay.Infrastructure.Recording;

namespace IRacingOverlay.App.Services;

/// <summary>
/// Opens a recording file and wraps a telemetry source so a real session can be
/// captured for later replay (<c>--record</c>). File-I/O glue, like
/// <see cref="SettingsService"/>: the format and the tee live in the tested
/// layers, and this just decides where the file goes and opens it.
///
/// Recordings land in a <c>recordings\</c> folder beside the settings file, so
/// they share the install/dev split and are cleaned up on uninstall. Each capture
/// is its own timestamped file - a recording is a debugging artifact, never
/// appended to.
/// </summary>
public static class RecordingService
{
    /// <param name="inner">The live or demo source to capture.</param>
    /// <param name="isInstalled">Chooses the folder, matching the settings split.</param>
    /// <param name="sourceKind">"Live" or "Demo", stored in the header.</param>
    public static Result Start(ITelemetrySource inner, bool isInstalled, string sourceKind)
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            SettingsLocation.FolderNameFor(isInstalled),
            "recordings");
        Directory.CreateDirectory(dir);

        var path = Path.Combine(dir, $"race-{DateTime.Now:yyyyMMdd-HHmmss}.jsonl");

        var header = new RecordingHeader
        {
            AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString(),
            SourceKind = sourceKind,
            StartedAtUtc = DateTimeOffset.UtcNow,
        };

        // A dedicated buffered writer; the recorder flushes each line itself, so a
        // crash keeps everything already written.
        var writer = new StreamWriter(path, append: false);

        return new Result(new RecordingTelemetrySource(inner, writer, header), path);
    }

    /// <param name="Source">The wrapping source to hand to the composition root in
    /// place of the inner one.</param>
    /// <param name="Path">Where the recording is being written, for telling the user.</param>
    public sealed record Result(ITelemetrySource Source, string Path);
}
