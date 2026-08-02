using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using IRacingOverlay.Core.Onboarding;
using IRacingOverlay.Core.Telemetry;

namespace IRacingOverlay.App.ViewModels;

/// <summary>
/// The one-time welcome card. It holds no state of its own beyond the demo pin
/// below - <see cref="FirstRunTracker"/> decides when the card is up, and the
/// card's text is fixed copy in the XAML.
///
/// Visibility is announced rather than bound: a <c>Window</c>'s own
/// <c>Visibility</c> property fights with <c>Show</c>/<c>Hide</c>, so the
/// composition root owns the window and this raises
/// <see cref="CardVisibilityChanged"/> when the answer changes.
/// </summary>
public sealed class WelcomeViewModel : OverlayViewModelBase
{
    private readonly FirstRunTracker _tracker;
    private bool _isCardVisible;
    private bool _isPinned;

    public WelcomeViewModel(string connectedLabel, bool alreadySeen)
        : base(connectedLabel)
    {
        _tracker = new FirstRunTracker(alreadySeen);
        DismissCommand = new RelayCommand(Dismiss);
    }

    /// <summary>Raised only when the answer changes - the alternative is a
    /// <c>Show</c>/<c>Hide</c> call on every telemetry frame.</summary>
    public event EventHandler<bool>? CardVisibilityChanged;

    /// <summary>Raised once, when the card is finished with for good, so the
    /// composition root can persist that.</summary>
    public event EventHandler? Seen;

    public ICommand DismissCommand { get; }

    public override void ApplyTelemetry(TelemetrySnapshot snapshot)
    {
        // Pinned by the demo panel: leave it up until it's dismissed, or the
        // demo's on-track player would take it down on the very next frame.
        if (_isPinned)
        {
            return;
        }

        var wasSeen = _tracker.IsSeen;

        Announce(_tracker.Update(IsInPits(snapshot), snapshot.SessionTimeSeconds));

        if (_tracker.IsSeen && !wasSeen)
        {
            Seen?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The sim going away takes the card down without spending it.</summary>
    public override void SetConnectionState(bool connected)
    {
        base.SetConnectionState(connected);

        if (!connected)
        {
            Announce(_tracker.Suspend());
        }
    }

    /// <summary>Demo-only: puts the card up wherever the demo driver happens to
    /// be, so the first-run experience can be looked at in a running app and not
    /// only in a render. Nothing on a shipping path calls this.</summary>
    public void ShowForDemo()
    {
        _isPinned = true;
        Announce(true);
    }

    /// <summary>Whether the player is somewhere a card can be read: in the pit
    /// lane or their box, or not in the car at all (the garage, the grid screen,
    /// spectating). A frame with no entry for the player car is treated the same
    /// way as being out of the car.</summary>
    private static bool IsInPits(TelemetrySnapshot snapshot)
    {
        if (!snapshot.IsOnTrack)
        {
            return true;
        }

        foreach (var car in snapshot.Cars)
        {
            if (car.CarIdx == snapshot.PlayerCarIdx)
            {
                return car.OnPitRoad;
            }
        }

        return true;
    }

    private void Dismiss()
    {
        var wasSeen = _tracker.IsSeen;

        _isPinned = false;
        _tracker.Dismiss();
        Announce(false);

        if (!wasSeen)
        {
            Seen?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Announce(bool isVisible)
    {
        if (isVisible == _isCardVisible)
        {
            return;
        }

        _isCardVisible = isVisible;
        CardVisibilityChanged?.Invoke(this, isVisible);
    }
}
