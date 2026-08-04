using System.Globalization;
using IRacingOverlay.Core.Strategy;

namespace IRacingOverlay.Core.Formatting;

/// <summary>
/// Display strings for the rivals' pit stops.
///
/// Written as a sentence for the same reason the pit-exit strip is: a bare
/// "+4.1" among the other figures on that panel would be one more number waiting
/// to be decoded. The car is named, the gap carries its unit and its referent
/// ("behind you"), and the learned lane cost the whole thing was built on is
/// stated beside it.
/// </summary>
public static class RivalStopFormat
{
    /// <summary>The question, with the car in it: "IF #63 PITS NOW".</summary>
    public static string Question(in RivalStopProjection projection) =>
        projection.HasProjection
            ? "IF #" + projection.Nearest.CarNumber + " PITS NOW"
            : string.Empty;

    /// <summary>
    /// The answer: "4.1s behind you", or "1.2s ahead of you" for a rival far
    /// enough up the road that even a stop leaves them there - which is the
    /// version of this that says the undercut cannot be covered.
    /// </summary>
    public static string Outcome(in RivalStopProjection projection) =>
        projection.HasProjection ? Rejoin(projection.Nearest) : TelemetryFormat.Placeholder;

    /// <summary>
    /// The working: the rival on the other side and the learned lane cost the whole
    /// thing was built on - "#12 would rejoin 34s behind you · costs them 29s".
    ///
    /// The cost sits here rather than beside the headline because the question
    /// already carries a car number up there, and the two together left the answer
    /// nowhere to be drawn. Down here it has the whole width, and it is the same
    /// figure the driver's own pit-exit strip states three lines above.
    /// </summary>
    public static string Working(in RivalStopProjection projection)
    {
        if (!projection.HasProjection)
        {
            return string.Empty;
        }

        // No "under yellow" qualifier here, though the projection carries the flag:
        // this line already runs to the panel's width with a second car on it, and
        // adding four more words trimmed the cost off the end - which is worse than
        // not qualifying it. The player's own strip states the caution three lines
        // above and quotes the same figure, so the qualifier is not lost, only
        // said once where there is room for it.
        var cost = "costs them "
            + projection.PitLossSeconds.ToString("0", CultureInfo.InvariantCulture) + "s";

        return projection.Second is { } second
            ? "#" + second.CarNumber + " rejoins " + Rejoin(second, spellOutTheReferent: false)
                + " · " + cost
            : cost;
    }

    /// <summary>
    /// "4.1s behind you" for the headline, "4.1s behind" on the working line. The
    /// referent is spelled out once, where the figure is read; repeating it below
    /// only cost the line its last few characters to trimming.
    /// </summary>
    private static string Rejoin(in RivalStop rival, bool spellOutTheReferent = true)
    {
        var gap = Math.Abs(rival.GapAfterStopSeconds);
        var side = rival.ReJoinsAhead ? "s ahead" : "s behind";
        var referent = rival.ReJoinsAhead ? " of you" : " you";

        return Seconds(gap) + side + (spellOutTheReferent ? referent : string.Empty);
    }

    /// <summary>
    /// A tenth under ten seconds, whole seconds above it - the same precision the
    /// pit-exit gaps use, and for the same reason: the figure is built on a learned
    /// pit loss quoted in whole seconds, so tenths beyond ten would claim a
    /// precision it doesn't have.
    /// </summary>
    private static string Seconds(double value) =>
        value < 10
            ? value.ToString("0.0", CultureInfo.InvariantCulture)
            : value.ToString("0", CultureInfo.InvariantCulture);
}
