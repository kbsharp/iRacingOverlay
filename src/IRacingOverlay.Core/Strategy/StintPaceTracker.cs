namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Learns which way this stint is going, by regressing the driver's own lap times
/// against how deep into the stint they were driven.
///
/// <b>What this is not.</b> It is not a tyre model, and it is deliberately not
/// called degradation. The slope through a stint is the <i>net</i> of two effects
/// pulling opposite ways: tyres going off makes laps slower, and a tank emptying
/// makes them faster. Separating the two would need a seconds-per-litre-of-weight
/// figure the sim never publishes, and inventing one is exactly the move this
/// project doesn't make. So the readout says what was measured - the lap times
/// this stint, and which way they are moving - and the driver can check it against
/// their own timing screen a lap later.
///
/// That the two effects are mixed makes a <i>losing</i> reading conservative
/// rather than misleading: fuel burn-off has been flattering the later laps the
/// whole time, so if the line still slopes upward the tyres are giving away at
/// least that much.
///
/// The same least-squares machinery as <see cref="SaveCostTracker"/>, and refused
/// as readily: a minimum of clean laps, anything more than 5% off the stint's best
/// dropped, and the whole thing thrown away at a pit stop, a tow or a session
/// change - a stint's pace says nothing about the next stint's.
/// </summary>
public sealed class StintPaceTracker
{
    /// <summary>A slope through four points is a coincidence. Six clean laps in the
    /// stint is the smallest sample worth quoting a trend from - the same bar the
    /// save-cost fit sets.</summary>
    private const int MinSamples = 6;

    /// <summary>An upper bound on one stint's laps, so a session that never sees pit
    /// road can't grow the list without limit. Long enough that no real stint on
    /// one tank reaches it.</summary>
    private const int MaxSamples = 120;

    /// <summary>Laps slower than this multiple of the stint's best are traffic, a
    /// mistake or a spin, not the tyres. One of them late in a stint would invent a
    /// degradation that isn't there.
    ///
    /// It also bounds how steep a reported trend can get: no kept lap is more than
    /// 5% off the best, so over six laps the line has only that much to climb.</summary>
    private const double OutlierLapTimeFactor = 1.05;

    /// <summary>
    /// A materiality floor, not a rounding one. Below three hundredths a lap, a
    /// whole twenty-lap stint separates its first lap from its last by half a
    /// second - which is inside the lap-to-lap scatter the outlier filter is
    /// already wading through, and changes nothing anyone would do. A fit that
    /// small is reported as no fit at all.
    /// </summary>
    private const double MinReportableSecondsPerLap = 0.03;

    private readonly List<Lap> _laps = [];

    private int _sessionNum = -1;
    private int? _currentLap;
    private double _lapStartTime;
    private bool _currentLapInvalidated;
    private int _stintLap;

    /// <summary>Clean laps banked in the current stint.</summary>
    public int SampleCount => _laps.Count;

    /// <summary>
    /// The trend the stint's laps support, or <see cref="StintPace.None"/> when
    /// they don't support one. Recomputed on demand: the outlier cutoff depends on
    /// the stint's best lap, which moves as the stint goes on.
    /// </summary>
    public StintPace Pace => Fit();

    /// <summary>Forgets everything, including which lap is in progress. A new
    /// session is a different car, track state and fuel load.</summary>
    public void Reset()
    {
        EndStint();
        _currentLap = null;
        _currentLapInvalidated = false;
    }

    /// <summary>
    /// Records this frame. Lap detection mirrors <see cref="SaveCostTracker"/>: a
    /// lap counts only when it was a single clean step that never touched pit road.
    /// Touching pit road also ends the stint outright - the laps before a stop
    /// describe tyres that are no longer on the car.
    /// </summary>
    public void Update(int sessionNum, int lap, double sessionTimeSeconds, bool onPitRoad)
    {
        if (sessionNum != _sessionNum)
        {
            _sessionNum = sessionNum;
            Reset();
        }

        if (_currentLap is null || lap < _currentLap)
        {
            // First frame, or the lap counter went backwards (tow / restart), which
            // is as much a break in the stint as a stop is.
            EndStint();
            BeginLap(lap, sessionTimeSeconds, onPitRoad);
            return;
        }

        if (lap == _currentLap)
        {
            if (onPitRoad)
            {
                _currentLapInvalidated = true;
                EndStint();
            }

            return;
        }

        var lapTime = sessionTimeSeconds - _lapStartTime;
        if (lap == _currentLap + 1 && !_currentLapInvalidated && lapTime > 0)
        {
            Record(++_stintLap, lapTime);
        }

        BeginLap(lap, sessionTimeSeconds, onPitRoad);
    }

    private void BeginLap(int lap, double sessionTimeSeconds, bool onPitRoad)
    {
        _currentLap = lap;
        _lapStartTime = sessionTimeSeconds;
        _currentLapInvalidated = onPitRoad;
    }

    private void EndStint()
    {
        _laps.Clear();
        _stintLap = 0;
    }

    private void Record(int stintLap, double seconds)
    {
        _laps.Add(new Lap(stintLap, seconds));

        if (_laps.Count > MaxSamples)
        {
            _laps.RemoveAt(0);
        }
    }

    /// <summary>
    /// Least squares of lap time against lap-in-stint, with every guard that stands
    /// between a slope and a number worth showing.
    /// </summary>
    private StintPace Fit()
    {
        if (_laps.Count < MinSamples)
        {
            return StintPace.None;
        }

        var bestLapTime = double.MaxValue;
        foreach (var lap in _laps)
        {
            bestLapTime = Math.Min(bestLapTime, lap.Seconds);
        }

        var cutoff = bestLapTime * OutlierLapTimeFactor;

        var count = 0;
        double sumStintLap = 0, sumSeconds = 0;

        foreach (var lap in _laps)
        {
            if (lap.Seconds > cutoff)
            {
                continue;
            }

            count++;
            sumStintLap += lap.StintLap;
            sumSeconds += lap.Seconds;
        }

        if (count < MinSamples)
        {
            return StintPace.None;
        }

        var meanStintLap = sumStintLap / count;
        var meanSeconds = sumSeconds / count;

        double covariance = 0, variance = 0;
        foreach (var lap in _laps)
        {
            if (lap.Seconds > cutoff)
            {
                continue;
            }

            var dx = lap.StintLap - meanStintLap;
            covariance += dx * (lap.Seconds - meanSeconds);
            variance += dx * dx;
        }

        if (variance <= 0)
        {
            return StintPace.None;
        }

        var secondsPerLap = covariance / variance;
        if (Math.Abs(secondsPerLap) < MinReportableSecondsPerLap)
        {
            return StintPace.None;
        }

        return new StintPace(secondsPerLap, count, _stintLap);
    }

    /// <summary>One clean lap: how deep into the stint it was, and how long it took.</summary>
    private readonly record struct Lap(int StintLap, double Seconds);
}
