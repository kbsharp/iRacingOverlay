namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// One rival, and where their stop would put them relative to the player.
/// </summary>
/// <param name="CarNumber">The rival's car number, e.g. "63".</param>
/// <param name="GapNowSeconds">Where they stand now: negative when they are ahead
/// of the player, positive when behind.</param>
/// <param name="GapAfterStopSeconds">Where they would stand having taken the
/// stop, in the same sign convention. Positive is the common case - a stop always
/// costs them the lane - and negative means they are far enough ahead that even a
/// stop leaves them there.</param>
public readonly record struct RivalStop(
    string CarNumber,
    double GapNowSeconds,
    double GapAfterStopSeconds)
{
    public bool IsAheadNow => GapNowSeconds < 0;

    public bool ReJoinsAhead => GapAfterStopSeconds < 0;
}

/// <summary>
/// The other half of the pit-stop question: not what stopping costs the player,
/// but what it would cost the people they are racing.
/// </summary>
/// <param name="Nearest">The rival whose stop matters most - the one ahead in
/// class if there is one, since that is the undercut being covered.</param>
/// <param name="Second">The rival on the other side, when there is one. Null
/// rather than a list: two is a call, twelve is a spreadsheet.</param>
/// <param name="PitLossSeconds">The learned cost of a stop the answer was built
/// on, shown so the driver can see what it assumed.</param>
/// <param name="UnderCaution">Whether that cost is the caution-flag one - stated
/// on the readout for the same reason the player's own strip states it, since the
/// two are drawn a few lines apart and must not disagree.</param>
public readonly record struct RivalStopProjection(
    RivalStop Nearest,
    RivalStop? Second,
    double PitLossSeconds,
    bool UnderCaution = false)
{
    /// <summary>No projection: not a race, no learned pit loss, or nobody in class
    /// with a classified gap to measure against.</summary>
    public static RivalStopProjection None { get; } =
        new(new RivalStop(string.Empty, 0, 0), null, 0);

    /// <summary>Null-tolerant on purpose: a <c>default(RivalStopProjection)</c>
    /// carries a null car number rather than an empty one, and the strip's whole
    /// job is naming the car.</summary>
    public bool HasProjection => !string.IsNullOrEmpty(Nearest.CarNumber);
}
