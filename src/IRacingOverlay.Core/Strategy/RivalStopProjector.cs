using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// The other half of the pit-stop question. <see cref="PitExitProjector"/> says
/// what stopping costs the player; this says what it would cost the people they
/// are racing - which is what decides whether the car being covered can undercut
/// them at all.
///
/// The arithmetic is the pit-exit projector's, pointed the other way. A rival's
/// gap to the player is the difference in their <c>F2Time</c>, and a stop adds the
/// learned lane cost to theirs, so their gap after it is simply
/// <c>gap + pitLoss</c>.
///
/// <b>This needs no rival fuel data</b>, which matters because the sim publishes
/// none. Nothing here is a guess at when they will stop or how much they will
/// take - it is their current gap plus the same field-learned pit loss every
/// other strategy readout spends, and it answers a question that is true whenever
/// they choose to go.
///
/// Restricted to the nearest rival on each side in the player's own class. The
/// car ahead leads, because that is the undercut being covered; twelve of these
/// would be a spreadsheet rather than a call.
/// </summary>
public static class RivalStopProjector
{
    /// <summary>
    /// Projects the rivals' stops, or returns <see cref="RivalStopProjection.None"/>
    /// when the question doesn't apply or can't be answered honestly.
    /// </summary>
    /// <param name="pitLossSeconds">The learned cost of a stop - see
    /// <see cref="PitLossTracker"/>. Null until enough stops have been seen, which
    /// suppresses the projection rather than guessing at it.</param>
    /// <param name="underCaution">Whether the caller passed the caution-flag cost,
    /// so the readout can say so. Under a caution this is the half of the question
    /// that matters most: a rival diving in now gives up far less, which is exactly
    /// when covering them stops being optional.</param>
    public static RivalStopProjection Compute(
        TelemetrySnapshot snapshot,
        SessionMetadata? metadata,
        double? pitLossSeconds,
        bool underCaution = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        // F2Time only means "behind the leader" in a race; other session types
        // report a best lap time in the same field, which would project nonsense.
        if (!IsRace(snapshot, metadata) || pitLossSeconds is not > 0)
        {
            return RivalStopProjection.None;
        }

        if (!TryFindPlayer(snapshot, out var player) || player.F2TimeSeconds < 0)
        {
            return RivalStopProjection.None;
        }

        var loss = pitLossSeconds.Value;
        var playerClass = ClassOf(metadata, player.CarIdx);

        // The nearest rival on each side, by gap rather than by position: a stop is
        // priced in seconds, so seconds are what decides who it is about.
        RivalStop? ahead = null;
        RivalStop? behind = null;

        foreach (var car in snapshot.Cars)
        {
            if (car.CarIdx == player.CarIdx || car.Surface == CarTrackSurface.NotInWorld)
            {
                continue;
            }

            // Cars absent from the roster are pace cars or spectators.
            if (metadata is not null && !metadata.DriversByCarIdx.ContainsKey(car.CarIdx))
            {
                continue;
            }

            if (car.F2TimeSeconds < 0 || ClassOf(metadata, car.CarIdx) != playerClass)
            {
                continue;
            }

            // A rival already in the lane isn't a stop to forecast - they are taking
            // it, and the gap is already moving at pit-lane speed.
            if (car.OnPitRoad || car.Surface == CarTrackSurface.InPitStall)
            {
                continue;
            }

            // The whole strip names the car, so one without a number has nothing to
            // say - and letting it take the nearest slot would silence a car that has.
            var number = NumberOf(metadata, car.CarIdx);
            if (number.Length == 0)
            {
                continue;
            }

            var gap = car.F2TimeSeconds - player.F2TimeSeconds;
            var rival = new RivalStop(
                CarNumber: number,
                GapNowSeconds: gap,
                GapAfterStopSeconds: gap + loss);

            if (gap < 0)
            {
                if (ahead is not { } current || gap > current.GapNowSeconds)
                {
                    ahead = rival;
                }
            }
            else if (behind is not { } currentBehind || gap < currentBehind.GapNowSeconds)
            {
                behind = rival;
            }
        }

        // The car ahead leads: covering an undercut is the decision this answers.
        // With nobody ahead in class, the one behind is still worth pricing - it
        // says whether they can jump you by stopping first.
        var nearest = ahead ?? behind;
        if (nearest is not { } primary)
        {
            return RivalStopProjection.None;
        }

        var second = ahead is null ? null : behind;

        return new RivalStopProjection(primary, second, loss, underCaution);
    }

    private static bool IsRace(TelemetrySnapshot snapshot, SessionMetadata? metadata)
    {
        var type = SessionFormat.ResolveSessionType(metadata?.SessionTypesByNum, snapshot.SessionNum);
        return SessionFormat.ShortType(type) == "RACE";
    }

    private static bool TryFindPlayer(TelemetrySnapshot snapshot, out CarTelemetry player)
    {
        foreach (var car in snapshot.Cars)
        {
            if (car.CarIdx == snapshot.PlayerCarIdx && car.Surface != CarTrackSurface.NotInWorld)
            {
                player = car;
                return true;
            }
        }

        player = default;
        return false;
    }

    private static string ClassOf(SessionMetadata? metadata, int carIdx) =>
        metadata is not null && metadata.DriversByCarIdx.TryGetValue(carIdx, out var driver)
            ? driver.ClassShortName
            : string.Empty;

    private static string NumberOf(SessionMetadata? metadata, int carIdx) =>
        metadata is not null && metadata.DriversByCarIdx.TryGetValue(carIdx, out var driver)
            ? driver.CarNumber
            : string.Empty;
}
