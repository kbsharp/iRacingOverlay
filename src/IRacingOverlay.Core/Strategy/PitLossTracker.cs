using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Learns what a pit stop costs at this track, in seconds, by watching the
/// whole field stop.
///
/// The number cannot be computed from the sim: iRacing publishes a pit speed
/// limit but not a pit-lane length, and the loss also depends on where entry
/// and exit rejoin the racing line. So it is measured instead - and measured
/// off *other people's* stops, not just the player's, because a projection that
/// only works after your own first stop arrives long after the decision it was
/// meant to inform.
///
/// The measurement is a car's growth in <c>F2Time</c> (time behind the session
/// leader) across its visit to pit road. That is precisely the quantity wanted:
/// how far back the stop dropped them, in the same currency the projection then
/// spends. Elapsed wall-clock time in the lane would need the racing-pace time
/// for the same stretch subtracted back off; F2Time has already done that
/// subtraction, because it is measured against a car that stayed out.
///
/// What it deliberately does not do is separate the drive-through from the time
/// stood still. A projection built on "transit + your predicted service time"
/// would need a fuel fill rate the sim never publishes, so the service half
/// would be a constant nobody could check. Reporting the observed total keeps
/// every part of the figure measured - and <see cref="MedianLossSeconds"/> is
/// shown on the widget, so the driver can see the number the projection used
/// and tell when it is wrong.
///
/// Samples are kept in two buckets, because a stop under a full-course caution
/// and a stop under green are not the same measurement: with the field gathered
/// up behind a pace car, the same trip down the lane drops you past far less
/// road. Mixing them would leave one median that is wrong in both directions.
/// The green figure stays <see cref="MedianLossSeconds"/>; the caution figure is
/// <see cref="CautionMedianLossSeconds"/>, and each has to learn on its own.
/// </summary>
public sealed class PitLossTracker
{
    /// <summary>Stops faster than this are a drive-through, a pit-road cut, or a
    /// car that never really stopped - not a service stop worth learning from.</summary>
    private const double MinPlausibleLossSeconds = 5.0;

    /// <summary>Beyond this the car served a penalty, repaired damage, or sat in
    /// its box waiting out a session. Real service stops don't take two minutes,
    /// and one such sample would drag the median a long way.</summary>
    private const double MaxPlausibleLossSeconds = 120.0;

    /// <summary>How many stops before the figure is worth acting on. One stop can
    /// be anyone's bad day; the median of three has seen the lane behave.</summary>
    private const int MinSamplesToTrust = 3;

    /// <summary>Only the recent past matters - the lane gets slower in the wet and
    /// faster as a race dries out.</summary>
    private const int MaxSamples = 12;

    private readonly Dictionary<int, CarState> _states = [];
    private readonly List<double> _samples = [];
    private readonly List<double> _cautionSamples = [];
    private readonly List<double> _sorted = [];

    private int _sessionNum = -1;

    /// <summary>Green-flag stops observed and accepted so far.</summary>
    public int SampleCount => _samples.Count;

    /// <summary>True once enough green-flag stops have been seen to trust the figure.</summary>
    public bool IsLearned => _samples.Count >= MinSamplesToTrust;

    /// <summary>Stops observed under a full-course caution.</summary>
    public int CautionSampleCount => _cautionSamples.Count;

    /// <summary>
    /// True once enough caution stops have been seen. The same three as the green
    /// figure, and reachable for the same reason it looked unreachable: a caution
    /// empties the field into the pit lane at once, so the samples arrive in a
    /// bunch or not at all.
    /// </summary>
    public bool IsCautionLearned => _cautionSamples.Count >= MinSamplesToTrust;

    /// <summary>
    /// The typical cost of a stop here, in seconds, or null until
    /// <see cref="IsLearned"/>. Median rather than mean: a single stop ruined by
    /// a slow release or a queue behind another car should not move it.
    /// </summary>
    public double? MedianLossSeconds => Median(_samples, IsLearned);

    /// <summary>
    /// The typical cost of a stop taken under a full-course caution, in seconds,
    /// or null until <see cref="IsCautionLearned"/>.
    ///
    /// This is the biggest single swing in any race that has cautions, and it is
    /// measured the same way everything else here is - off the field, in the same
    /// currency, with the sample count carried to the readout so a thin one can be
    /// seen for what it is.
    /// </summary>
    public double? CautionMedianLossSeconds => Median(_cautionSamples, IsCautionLearned);

    /// <summary>
    /// The <b>fastest</b> stop seen here, or null until <see cref="IsLearned"/>.
    ///
    /// This is the splash-and-dash stand-in. The sim publishes no fill rate, so the
    /// stationary half of a stop can't be computed - but a stop that only takes a
    /// few litres is the shortest kind of stop there is, and the shortest one the
    /// field has actually made is a measurement of exactly that. Minimum rather
    /// than median on purpose: the median is a typical <i>full</i> service, which is
    /// the wrong thing to price a splash against.
    ///
    /// It is a floor, not a promise. The quickest stop in the sample might have
    /// been someone taking nothing at all, which is why the readout carrying it
    /// says "~" and the whole strip states what it spent.
    /// </summary>
    public double? FastestLossSeconds
    {
        get
        {
            if (!IsLearned)
            {
                return null;
            }

            var fastest = double.MaxValue;
            foreach (var sample in _samples)
            {
                fastest = Math.Min(fastest, sample);
            }

            return fastest;
        }
    }

    /// <summary>Forgets everything. Called automatically when the session changes -
    /// a practice lane and a race lane are not the same measurement.</summary>
    public void Reset()
    {
        _states.Clear();
        _samples.Clear();
        _cautionSamples.Clear();
    }

    private double? Median(List<double> samples, bool learned)
    {
        if (!learned)
        {
            return null;
        }

        _sorted.Clear();
        _sorted.AddRange(samples);
        _sorted.Sort();

        var mid = _sorted.Count / 2;
        return _sorted.Count % 2 == 1
            ? _sorted[mid]
            : (_sorted[mid - 1] + _sorted[mid]) / 2.0;
    }

    /// <summary>
    /// Records this frame. Watches each car for the two pit-road edges: crossing
    /// in banks where the car stood relative to the leader, crossing back out
    /// banks the difference.
    ///
    /// A stop is only measured when both edges were actually seen. A car that was
    /// already in the lane when we started watching has no "before", and measuring
    /// from the first in-lane frame would report a fraction of the real loss - the
    /// stop would look cheap, which is the one direction the error must not go.
    ///
    /// The flag flying at entry decides which bucket the stop lands in, and it has
    /// to still be flying at exit for the stop to be banked at all. A caution
    /// thrown while a car is being serviced compresses the whole field toward it,
    /// and a restart while it is in the box spreads the field back out again -
    /// either way the two ends of the measurement are taken against fields of
    /// different shapes, and the answer belongs to neither bucket.
    /// </summary>
    public void Update(TelemetrySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.SessionNum != _sessionNum)
        {
            _sessionNum = snapshot.SessionNum;
            Reset();
        }

        var underCaution = SessionFlagResolver.IsFullCourseCaution(snapshot.Flags);

        foreach (var car in snapshot.Cars)
        {
            // A disconnect mid-stop drops the car's history rather than banking a
            // half-measured stop when it reappears.
            if (car.Surface == CarTrackSurface.NotInWorld)
            {
                _states.Remove(car.CarIdx);
                continue;
            }

            var inStall = car.Surface == CarTrackSurface.InPitStall;
            var inLane = car.OnPitRoad || inStall;
            var known = _states.TryGetValue(car.CarIdx, out var state);

            if (inLane)
            {
                // Entry is the last value seen *on track*: F2Time is already
                // climbing by the first in-lane frame.
                state = known && !state.InLane
                    ? state with
                    {
                        InLane = true,
                        EntryF2 = state.LastOnTrackF2,
                        UnderCaution = underCaution,
                        FlagHeld = true,
                        Serviced = inStall,
                    }
                    : state;

                if (known)
                {
                    _states[car.CarIdx] = state with
                    {
                        Serviced = state.Serviced || inStall,
                        FlagHeld = state.FlagHeld && underCaution == state.UnderCaution,
                    };
                }

                continue;
            }

            if (known && state.InLane && IsUsable(state.EntryF2) && IsUsable(car.F2TimeSeconds))
            {
                Record(car.F2TimeSeconds - state.EntryF2, state with
                {
                    FlagHeld = state.FlagHeld && underCaution == state.UnderCaution,
                });
            }

            _states[car.CarIdx] = new CarState(
                InLane: false,
                LastOnTrackF2: car.F2TimeSeconds,
                EntryF2: 0,
                UnderCaution: false,
                FlagHeld: true,
                Serviced: false);
        }
    }

    /// <summary>
    /// iRacing reports a negative F2Time for a car with no classified gap yet.
    /// Zero is kept: that is the leader, who pits like everyone else. A lead
    /// change during their stop does corrupt that one sample - which is what the
    /// plausibility bounds and the median are there to absorb.
    /// </summary>
    private static bool IsUsable(double f2Seconds) => f2Seconds >= 0;

    /// <summary>
    /// Banks one stop, if it looks like a stop, in the bucket its flag belongs to.
    /// The bounds are wide on purpose: they exist to throw out drive-throughs and
    /// damage repairs, not to nudge the figure toward what a pit stop "should" cost.
    /// </summary>
    private void Record(double lossSeconds, in CarState visit)
    {
        // Measured across a flag change, so neither end means what it should.
        if (!visit.FlagHeld || lossSeconds > MaxPlausibleLossSeconds)
        {
            return;
        }

        if (visit.UnderCaution)
        {
            // The green floor would throw out exactly the samples this bucket
            // exists for: under a caution a cheap stop is the whole point, and one
            // that costs four seconds is a real measurement rather than a car that
            // clipped the lane. What tells a service stop from a car merely
            // trundling through here is that it stood in its box, which the sim
            // publishes directly - so that, not a time floor, is the filter.
            if (lossSeconds < 0 || !visit.Serviced)
            {
                return;
            }

            Add(_cautionSamples, lossSeconds);
            return;
        }

        if (lossSeconds < MinPlausibleLossSeconds)
        {
            return;
        }

        Add(_samples, lossSeconds);
    }

    private static void Add(List<double> samples, double lossSeconds)
    {
        samples.Add(lossSeconds);

        if (samples.Count > MaxSamples)
        {
            samples.RemoveAt(0);
        }
    }

    /// <summary>
    /// One car's progress through the lane. <see cref="LastOnTrackF2"/> is carried
    /// so that entry can be taken from before the lane started inflating it;
    /// <see cref="UnderCaution"/> is the flag at entry, <see cref="FlagHeld"/> goes
    /// false if it changed before the car came back out, and
    /// <see cref="Serviced"/> records whether the car ever stood in its box.
    /// </summary>
    private readonly record struct CarState(
        bool InLane,
        double LastOnTrackF2,
        double EntryF2,
        bool UnderCaution,
        bool FlagHeld,
        bool Serviced);
}
