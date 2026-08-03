namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Turns the measured stint trend into the decision it serves: extend the stint,
/// or take the stop.
///
/// The arithmetic is one line. A stint losing <c>r</c> seconds a lap has, by its
/// <c>n</c>th lap, given away <c>r · n(n−1)/2</c> against the pace it started on.
/// Set that equal to the learned cost of a stop and solve for <c>n</c>: past that
/// many laps, staying out has cost more than stopping would have.
///
/// <b>The assumption, stated.</b> That answer treats a stop as resetting the car
/// to the pace this stint began at, for the seconds
/// <see cref="PitLossTracker"/> has measured the lane to cost. Both halves are
/// measured; the reset is the assumption, and it is why the figure is a horizon
/// to think against rather than an instruction. The widget shows the pit loss it
/// spent, as the pit-exit strip does, so the driver can see what moved it.
///
/// It refuses more often than it answers. There is no answer while the laps are
/// getting <i>quicker</i> - nothing is being given up - none before the lane's
/// cost has been learned, and none that lies more than one whole observed stint
/// past the laps actually driven, which is the same extrapolation limit
/// <see cref="FuelSavePlanner"/> applies to the save-cost fit.
/// </summary>
public static class StintOutlookPlanner
{
    /// <summary>
    /// How far past the stint driven so far the answer may be read. One whole
    /// observed stint further is already generous; past that the number is about
    /// laps nobody has driven.
    /// </summary>
    private const int MaxExtrapolationFactor = 2;

    /// <summary>
    /// Builds the outlook, or returns <see cref="StintOutlook.None"/> when the
    /// stint's laps have said nothing yet.
    /// </summary>
    /// <param name="pace">The measured trend through this stint.</param>
    /// <param name="pitLossSeconds">The learned cost of a stop, when it is known.</param>
    public static StintOutlook Compute(in StintPace pace, double? pitLossSeconds)
    {
        if (!pace.IsKnown)
        {
            return StintOutlook.None;
        }

        var loss = pitLossSeconds is > 0 ? pitLossSeconds : null;

        return new StintOutlook(pace, WorthwhileLaps(pace, loss), loss);
    }

    private static int? WorthwhileLaps(in StintPace pace, double? pitLossSeconds)
    {
        // Laps that are getting quicker aren't costing anything, so there is no
        // crossing point to name.
        if (pace.SecondsLostPerLap <= 0 || pitLossSeconds is not { } stop)
        {
            return null;
        }

        // The largest n with r·n(n−1)/2 <= stop, i.e. the last lap whose cumulative
        // loss still hasn't reached what a stop costs.
        var laps = (int)Math.Floor(
            (1 + Math.Sqrt(1 + 8 * stop / pace.SecondsLostPerLap)) / 2);

        if (laps < 1 || laps > pace.StintLap * MaxExtrapolationFactor)
        {
            return null;
        }

        return laps;
    }
}
