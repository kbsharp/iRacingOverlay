using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.Core.Onboarding;

/// <summary>What should happen to the welcome card in response to the latest
/// observation.</summary>
public enum WelcomeCardAction
{
    /// <summary>Leave the card exactly as it is.</summary>
    None,

    /// <summary>Put it on screen.</summary>
    Show,

    /// <summary>Take it off screen.</summary>
    Hide,
}

/// <summary>
/// One decision from <see cref="FirstRunGate"/>: what to do with the card, and
/// whether this is the moment to record that the user has had it. The two are
/// separate because the card can go away without ever having been seen (it was
/// never shown) and can be marked seen without a window to hide.
/// </summary>
public readonly record struct WelcomeDecision(WelcomeCardAction Action, bool MarkSeen)
{
    public static WelcomeDecision Nothing => new(WelcomeCardAction.None, MarkSeen: false);
}

/// <summary>
/// Decides when the first-run welcome card appears and when it is finished with,
/// for good.
///
/// The card exists because the app's first 30 seconds currently say nothing: on a
/// fresh install it either sits behind a tray icon Windows has hidden, or shows
/// three panels and hides three more that are working exactly as intended. Both
/// read as "nothing happened".
///
/// Two rules shape the timing, and they pull in opposite directions:
///
/// <list type="bullet">
/// <item>It must never appear while the user is driving. A racing overlay that
/// puts a card with a button on it over the track at 200 km/h has failed at being
/// a racing overlay - the same rule the trial nag will follow.</item>
/// <item>It must still be seen. So it is not simply skipped when the app starts
/// mid-session: it stays <i>pending</i> until a quiet moment (the pits, the
/// garage, or the sim not being open at all, which is the common case since the
/// overlay is usually started first).</item>
/// </list>
///
/// Driving away from a card that <i>was</i> on screen retires it - the user had
/// it in front of them and got on with the session, which is answer enough.
/// Driving with it never shown leaves it pending, so someone who installs mid-race
/// still gets it when they come in.
/// </summary>
public sealed class FirstRunGate
{
    private bool _seen;
    private bool _showing;

    /// <param name="hasSeenWelcome">The persisted flag from
    /// <c>OverlaySettings.HasSeenWelcome</c>. True retires the gate outright: every
    /// call returns <see cref="WelcomeDecision.Nothing"/> forever.</param>
    public FirstRunGate(bool hasSeenWelcome) => _seen = hasSeenWelcome;

    /// <summary>Whether the card is currently on screen.</summary>
    public bool IsShowing => _showing;

    /// <summary>Whether the card is done with. Once true it never goes back.</summary>
    public bool HasBeenSeen => _seen;

    /// <summary>
    /// Feeds the gate the current state of the car. Called once at startup with
    /// <paramref name="isDriving"/> false (the sim usually isn't even open yet)
    /// and then on every telemetry frame.
    /// </summary>
    public WelcomeDecision Observe(bool isDriving)
    {
        if (_seen)
        {
            return WelcomeDecision.Nothing;
        }

        if (isDriving)
        {
            // Out on track with the card up: they've seen it and driven off. Retire
            // it. Out on track without it ever having been shown leaves it pending
            // rather than burning it on a moment it was never allowed to use.
            return _showing ? MarkSeen(WelcomeCardAction.Hide) : WelcomeDecision.Nothing;
        }

        if (_showing)
        {
            return WelcomeDecision.Nothing;
        }

        _showing = true;
        return new WelcomeDecision(WelcomeCardAction.Show, MarkSeen: false);
    }

    /// <summary>The user pressed the button. Retires the card whether or not it
    /// was on screen, so a dismissal can never be lost.</summary>
    public WelcomeDecision Dismiss()
        => _seen
            ? WelcomeDecision.Nothing
            : MarkSeen(_showing ? WelcomeCardAction.Hide : WelcomeCardAction.None);

    /// <summary>
    /// Whether the player is out on track under their own steam, as opposed to in
    /// the garage, in the pit box, or trundling down the pit lane - the moments
    /// where a card is an interruption rather than an intrusion.
    ///
    /// A snapshot with no entry for the player's car (the roster hasn't caught up)
    /// falls back to the sim's own on-track flag, which is the cautious answer:
    /// treat it as driving and wait for a quieter frame.
    /// </summary>
    public static bool IsDriving(TelemetrySnapshot snapshot)
    {
        if (!snapshot.IsOnTrack)
        {
            return false;
        }

        foreach (var car in snapshot.Cars)
        {
            if (car.CarIdx == snapshot.PlayerCarIdx)
            {
                return !car.OnPitRoad;
            }
        }

        return true;
    }

    private WelcomeDecision MarkSeen(WelcomeCardAction action)
    {
        _seen = true;
        _showing = false;
        return new WelcomeDecision(action, MarkSeen: true);
    }
}
