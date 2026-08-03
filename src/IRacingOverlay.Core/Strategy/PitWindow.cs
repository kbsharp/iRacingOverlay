namespace IRacingOverlay.Core.Strategy;

/// <summary>
/// The laps between which the next stop can be taken, named as lap numbers the
/// driver can read off their own dash.
/// </summary>
/// <param name="OpensOnLap">The earliest lap worth stopping on - the first lap
/// from which one fill reaches the finish. Stop before it and the fill is bigger
/// than the tank can hold, so a tankful has been thrown away.</param>
/// <param name="ClosesOnLap">The last lap that can be completed on the fuel in
/// the tank. Stop after it and the car is dry.</param>
/// <param name="LapsUntilOpen">Laps until the window opens; 0 once it is open.</param>
/// <param name="LapsUntilClose">Laps until the window closes; 0 on the last lap
/// it can be taken.</param>
/// <param name="IsOpen">Whether the current lap is inside the window.</param>
/// <param name="OneFillReachesFinish">Whether a single fill taken inside this
/// window actually reaches the flag. False in a multi-stop race, where there is
/// no earliest useful lap - stopping early wastes nothing you were going to use -
/// so the window opens immediately and the fuel widget's "+n stops" note carries
/// the rest.</param>
public readonly record struct PitWindow(
    int OpensOnLap,
    int ClosesOnLap,
    int LapsUntilOpen,
    int LapsUntilClose,
    bool IsOpen,
    bool OneFillReachesFinish)
{
    /// <summary>No window to draw: the tank already reaches the finish, or the
    /// burn, race length or tank capacity isn't known.</summary>
    public static PitWindow None { get; } = new(0, 0, 0, 0, false, false);

    public bool HasWindow => ClosesOnLap > 0;
}
