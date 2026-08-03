using IRacingOverlay.Core.Formatting;
using IRacingOverlay.Core.Fuel;
using IRacingOverlay.Core.Relative;
using IRacingOverlay.Core.Session;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Where the player finishes if the last minute of racing carries on to the flag.
///
/// The catch/defend maths on the relative's rows was built, tested and then
/// switched off, because <c>▲ 0.2</c> beside a driver's name is a rate nobody can
/// read without being taught it. The maths was never the problem. Aggregated over
/// the class it produces a number that needs no teaching at all: apply each
/// rival's closing rate over the laps that are left, and count who ends up where.
///
/// The gap between two cars is the difference in their <c>F2Time</c> - the same
/// currency the standings' gaps and the pit-exit projection already use, and the
/// one that makes lapped traffic sort itself out without laps being counted
/// separately. A least-squares slope through a minute of those gaps is the rate,
/// converted to seconds per lap because that is the unit a driver thinks in.
///
/// <b>The assumptions, both stated on the widget:</b> everyone holds their
/// current pace, and nobody stops again. Neither is a guess dressed as a
/// measurement - they are what "from here" means, and the strip says so.
///
/// It self-suppresses hard. Outside a race there is no F2Time to read; more than
/// <see cref="MaxLapsToProject"/> laps from the flag a minute of gaps cannot
/// vouch for the answer; and with no rival's gap moving in a way that minute can
/// vouch for, there is nothing to project at all.
/// </summary>
public sealed class FinishProjector
{
    /// <summary>How far back the regression looks. Longer than the relative's 45s
    /// because this answers a race-long question rather than "is this pass coming",
    /// and a rate that reshapes the finishing order should not turn over in a
    /// corner.</summary>
    private const double WindowSeconds = 60;

    /// <summary>Minimum spread of samples before a rate is trustworthy.</summary>
    private const double MinSpanSeconds = 20;

    private const int MinSamples = 8;

    /// <summary>A single-frame gap change larger than this is a pit stop, a tow, or
    /// a lapping - not pace. Regressing across one invents a rate that never
    /// happened, so the history starts again.</summary>
    private const double DiscontinuitySeconds = 3.0;

    /// <summary>Below this the gap is holding. Still a measurement, and still
    /// counted as one - it just moves nobody.</summary>
    private const double HoldingThresholdPerLap = 0.05;

    /// <summary>
    /// Beyond this the flag is too far out for a minute of gaps to say anything
    /// about it: tyres, fuel loads and traffic all change in between. The same
    /// self-suppression the traffic forecast applies past three laps, at the scale
    /// this question is asked on.
    /// </summary>
    private const int MaxLapsToProject = 10;

    private readonly Dictionary<int, History> _histories = [];
    private readonly List<int> _stale = [];

    private int _sessionNum = -1;

    /// <summary>The current projection, or <see cref="FinishProjection.None"/>.</summary>
    public FinishProjection Projection { get; private set; } = FinishProjection.None;

    /// <summary>Drops every gap history. Called automatically on a session change.</summary>
    public void Reset()
    {
        _histories.Clear();
        Projection = FinishProjection.None;
    }

    /// <summary>Records this frame's gaps and recomputes the projection.</summary>
    public void Update(TelemetrySnapshot snapshot, SessionMetadata? metadata)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.SessionNum != _sessionNum)
        {
            _sessionNum = snapshot.SessionNum;
            Reset();
        }

        if (!IsRace(snapshot, metadata)
            || !TryFindPlayer(snapshot, out var player)
            || player.F2TimeSeconds < 0)
        {
            Projection = FinishProjection.None;
            return;
        }

        var lapTime = RelativeCalculator.ResolveLapTimeSeconds(metadata, snapshot.PlayerCarIdx);
        var playerClass = ClassOf(metadata, player.CarIdx);

        RecordGaps(snapshot, metadata, player, playerClass);
        Prune(snapshot);

        Projection = Project(snapshot, metadata, player, playerClass, lapTime);
    }

    private void RecordGaps(
        TelemetrySnapshot snapshot, SessionMetadata? metadata, in CarTelemetry player, string playerClass)
    {
        foreach (var car in snapshot.Cars)
        {
            if (!IsRival(car, metadata, player, playerClass))
            {
                continue;
            }

            if (!_histories.TryGetValue(car.CarIdx, out var history))
            {
                _histories[car.CarIdx] = history = new History();
            }

            // Signed, and in the player's favour when negative: a car ahead of the
            // player carries less time behind the leader than they do.
            history.Add(snapshot.SessionTimeSeconds, car.F2TimeSeconds - player.F2TimeSeconds);
        }
    }

    private FinishProjection Project(
        TelemetrySnapshot snapshot,
        SessionMetadata? metadata,
        in CarTelemetry player,
        string playerClass,
        double lapTime)
    {
        var laps = FuelStrategyCalculator.EstimateRaceLapsRemaining(
            snapshot.SessionLapsRemain, snapshot.SessionTimeRemainSeconds, lapTime);

        if (laps is not { } lapsRemaining || lapsRemaining < 1 || lapsRemaining > MaxLapsToProject)
        {
            return FinishProjection.None;
        }

        var wholeLaps = (int)lapsRemaining;
        var aheadNow = 0;
        var aheadAtFlag = 0;
        var rated = 0;

        foreach (var car in snapshot.Cars)
        {
            if (!IsRival(car, metadata, player, playerClass))
            {
                continue;
            }

            var gap = car.F2TimeSeconds - player.F2TimeSeconds;
            if (gap < 0)
            {
                aheadNow++;
            }

            // Cars whose gap the window can't vouch for are taken as holding
            // station, which is the conservative reading: they move nobody.
            var rate = 0.0;
            if (_histories.TryGetValue(car.CarIdx, out var history)
                && history.TrySlopePerLap(lapTime, out var perLap))
            {
                rated++;
                rate = Math.Abs(perLap) < HoldingThresholdPerLap ? 0 : perLap;
            }

            if (gap + rate * wholeLaps < 0)
            {
                aheadAtFlag++;
            }
        }

        // Nobody's gap is moving in a way a minute of racing can vouch for, so
        // "at the flag" would just be "where you are", dressed up as a forecast.
        if (rated == 0)
        {
            return FinishProjection.None;
        }

        return new FinishProjection(
            ClassPosition: aheadAtFlag + 1,
            CurrentClassPosition: aheadNow + 1,
            PositionsGained: aheadNow - aheadAtFlag,
            LapsRemaining: wholeLaps,
            RatedRivals: rated);
    }

    /// <summary>
    /// A car worth projecting: in the player's class, in the world, on the roster,
    /// and carrying a classified gap to the leader.
    /// </summary>
    private static bool IsRival(
        in CarTelemetry car, SessionMetadata? metadata, in CarTelemetry player, string playerClass)
    {
        if (car.CarIdx == player.CarIdx || car.Surface == CarTrackSurface.NotInWorld)
        {
            return false;
        }

        // Cars absent from the roster are pace cars or spectators.
        if (metadata is not null && !metadata.DriversByCarIdx.ContainsKey(car.CarIdx))
        {
            return false;
        }

        return car.F2TimeSeconds >= 0 && ClassOf(metadata, car.CarIdx) == playerClass;
    }

    /// <summary>
    /// Forgets cars that have left the field. Without this a car that disconnects
    /// and returns brings a history regressed across the time it was away.
    /// </summary>
    private void Prune(TelemetrySnapshot snapshot)
    {
        _stale.Clear();

        foreach (var (carIdx, history) in _histories)
        {
            if (snapshot.SessionTimeSeconds - history.LastSampleTime > WindowSeconds)
            {
                _stale.Add(carIdx);
            }
        }

        foreach (var carIdx in _stale)
        {
            _histories.Remove(carIdx);
        }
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

    /// <summary>One rival's rolling window of signed gaps.</summary>
    private sealed class History
    {
        private readonly List<(double Time, double Gap)> _samples = [];

        public double LastSampleTime { get; private set; }

        public void Add(double time, double gap)
        {
            if (_samples.Count > 0)
            {
                var last = _samples[^1];

                // The same frame re-rendered is not new information, and recording
                // it twice would weight that instant double in the regression.
                if (time == last.Time)
                {
                    return;
                }

                // Time running backwards is a restart or a replay scrub; a gap that
                // jumps is a stop, a tow or a lapping.
                if (time < last.Time || Math.Abs(gap - last.Gap) > DiscontinuitySeconds)
                {
                    _samples.Clear();
                }
            }

            _samples.Add((time, gap));
            LastSampleTime = time;

            var cutoff = time - WindowSeconds;
            var drop = 0;
            while (drop < _samples.Count && _samples[drop].Time < cutoff)
            {
                drop++;
            }

            if (drop > 0)
            {
                _samples.RemoveRange(0, drop);
            }
        }

        /// <summary>
        /// Least-squares slope of the gap against time, expressed per lap. False
        /// when the window doesn't hold enough of a spread to mean anything.
        /// </summary>
        public bool TrySlopePerLap(double lapTimeSeconds, out double perLap)
        {
            perLap = 0;

            if (_samples.Count < MinSamples || lapTimeSeconds <= 0)
            {
                return false;
            }

            if (_samples[^1].Time - _samples[0].Time < MinSpanSeconds)
            {
                return false;
            }

            double sumT = 0, sumG = 0;
            foreach (var (time, gap) in _samples)
            {
                sumT += time;
                sumG += gap;
            }

            var meanT = sumT / _samples.Count;
            var meanG = sumG / _samples.Count;

            double covariance = 0, variance = 0;
            foreach (var (time, gap) in _samples)
            {
                var dt = time - meanT;
                covariance += dt * (gap - meanG);
                variance += dt * dt;
            }

            if (variance <= 0)
            {
                return false;
            }

            perLap = covariance / variance * lapTimeSeconds;
            return true;
        }
    }
}
