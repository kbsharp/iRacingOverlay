using System.Globalization;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Formatting;

/// <summary>
/// Display strings for the pit window.
///
/// Lap numbers carry an "L" so they read as laps rather than as another pair of
/// figures on a panel already full of litres and seconds, and the countdown says
/// which edge it is counting to. "opens in 3" and "closes in 3" are the same
/// number and opposite instructions, so the verb is the information.
/// </summary>
public static class PitWindowFormat
{
    /// <summary>The window itself, e.g. "L18 – L24".</summary>
    public static string Laps(in PitWindow window) =>
        window.HasWindow
            ? "L" + Lap(window.OpensOnLap) + " – L" + Lap(window.ClosesOnLap)
            : TelemetryFormat.Placeholder;

    /// <summary>
    /// Which side of the window the driver is on, and how far: "opens in 3",
    /// "closes in 2", or "closes this lap" for the last one it can be taken on.
    /// </summary>
    public static string Countdown(in PitWindow window)
    {
        if (!window.HasWindow)
        {
            return string.Empty;
        }

        if (!window.IsOpen)
        {
            return "opens in " + Lap(window.LapsUntilOpen);
        }

        return window.LapsUntilClose == 0
            ? "closes this lap"
            : "closes in " + Lap(window.LapsUntilClose);
    }

    private static string Lap(int value) => value.ToString(CultureInfo.InvariantCulture);
}
