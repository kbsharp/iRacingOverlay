using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// Prices a stop taken under the caution that is out right now.
///
/// The arithmetic is a subtraction, which is the point: both figures come from
/// <see cref="PitLossTracker"/>, measured off the field in the same currency, so
/// the difference between them is measured too. Nothing here is modelled.
///
/// It answers only while a full-course caution is actually flying. Outside one
/// there is no decision to make, and a strip that showed a caution price under
/// green would be a number waiting for a use rather than a call.
/// </summary>
public static class CautionStopPricer
{
    /// <summary>
    /// Returns <see cref="CautionStop.None"/> unless a full-course caution is out
    /// <i>and</i> enough stops have been seen under one to have a median. The first
    /// caution of a race generally produces the second condition only after the
    /// lane has filled - the strip stays silent until then rather than pricing the
    /// stop off the green figure, which would say a yellow stop costs twice what
    /// it does.
    /// </summary>
    /// <param name="flags">This frame's raised flags; only
    /// <see cref="SessionFlagResolver.IsFullCourseCaution"/> counts, because a local
    /// yellow leaves the rest of the field at racing speed.</param>
    /// <param name="cautionLossSeconds"><see cref="PitLossTracker.CautionMedianLossSeconds"/>.</param>
    /// <param name="cautionSampleCount"><see cref="PitLossTracker.CautionSampleCount"/>.</param>
    /// <param name="greenLossSeconds"><see cref="PitLossTracker.MedianLossSeconds"/>,
    /// for the comparison; null is tolerated and simply drops it.</param>
    public static CautionStop Compute(
        SessionFlags flags,
        double? cautionLossSeconds,
        int cautionSampleCount,
        double? greenLossSeconds)
    {
        if (!SessionFlagResolver.IsFullCourseCaution(flags))
        {
            return CautionStop.None;
        }

        if (cautionLossSeconds is not { } loss || cautionSampleCount <= 0)
        {
            return CautionStop.None;
        }

        return new CautionStop(loss, greenLossSeconds, cautionSampleCount);
    }
}
