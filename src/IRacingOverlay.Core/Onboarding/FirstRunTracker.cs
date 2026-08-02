namespace IRacingOverlay.Core.Onboarding;

/// <summary>
/// Decides when the one-time welcome card is on screen.
///
/// The card exists because the app says nothing on first launch, and three of
/// its panels are invisible until they have something to report - which reads
/// as broken rather than as designed. It is shown once, in the pits, and never
/// again.
///
/// The rule that matters is the safety one: <b>the card must never appear over
/// a moving car.</b> So it is only ever offered before the driver has left the
/// pits for the first time in this run of the app. The moment they go out, the
/// card is done until the next launch - it can't come back at a mid-race stop,
/// where the panels it would cover are the ones being read.
///
/// Feed <see cref="Update"/> every telemetry frame; a frame arriving is what
/// "the sim is connected" means here, and <see cref="Suspend"/> covers the sim
/// going away. Not thread-safe - call from a single thread.
/// </summary>
public sealed class FirstRunTracker
{
    /// <summary>How long the card may sit on screen before it counts as read.
    /// Without this a driver who glances at it and drives out would be shown it
    /// again next launch; with it, "never shown again" doesn't depend on them
    /// finding the button.</summary>
    public const double AutoDismissAfterVisibleSeconds = 30;

    /// <summary>Frame gaps longer than this are treated as a jump (a session
    /// change, a paused sim) rather than elapsed reading time.</summary>
    private const double MaxFrameGapSeconds = 5;

    private bool _hasLeftThePits;
    private double _visibleSeconds;
    private double? _lastSessionTimeSeconds;

    /// <param name="alreadySeen">Whether the user has already dismissed the card
    /// in an earlier run (persisted in settings).</param>
    public FirstRunTracker(bool alreadySeen)
    {
        IsSeen = alreadySeen;
    }

    /// <summary>Whether the card is finished with, permanently: dismissed by the
    /// user or left on screen long enough to count as read. The caller persists
    /// this so the next run starts with <c>alreadySeen</c> set.</summary>
    public bool IsSeen { get; private set; }

    /// <summary>Whether the card belongs on screen right now.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>How long the card has been on screen so far, in seconds of
    /// session time. Exposed for tests and diagnostics.</summary>
    public double VisibleSeconds => _visibleSeconds;

    /// <summary>Applies one telemetry frame and returns the new
    /// <see cref="IsVisible"/>.</summary>
    /// <param name="isInPits">Whether the player is in the pits, in their box,
    /// or not in the car at all - anywhere they can read a card safely.</param>
    /// <param name="sessionTimeSeconds">The frame's session time, used only to
    /// measure how long the card has been up.</param>
    public bool Update(bool isInPits, double sessionTimeSeconds)
    {
        var previous = _lastSessionTimeSeconds;
        _lastSessionTimeSeconds = sessionTimeSeconds;

        if (!isInPits)
        {
            _hasLeftThePits = true;
        }

        if (IsSeen || _hasLeftThePits)
        {
            return IsVisible = false;
        }

        // Only count time the card was actually up: the first frame that shows it
        // has been visible for nothing yet.
        if (IsVisible && previous is { } last)
        {
            var elapsed = sessionTimeSeconds - last;
            if (elapsed > 0 && elapsed <= MaxFrameGapSeconds)
            {
                _visibleSeconds += elapsed;
            }
        }

        if (_visibleSeconds >= AutoDismissAfterVisibleSeconds)
        {
            IsSeen = true;
            return IsVisible = false;
        }

        return IsVisible = true;
    }

    /// <summary>Takes the card down without deciding anything - the sim has gone
    /// away, so there are no frames to reason about. The next
    /// <see cref="Update"/> puts it back if it's still owed.</summary>
    public bool Suspend() => IsVisible = false;

    /// <summary>The user pressed the button. Done, permanently.</summary>
    public void Dismiss()
    {
        IsSeen = true;
        IsVisible = false;
    }
}
