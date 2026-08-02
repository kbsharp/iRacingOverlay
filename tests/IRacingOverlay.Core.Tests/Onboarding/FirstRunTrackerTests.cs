using IRacingOverlay.Core.Onboarding;

namespace IRacingOverlay.Core.Tests.Onboarding;

public class FirstRunTrackerTests
{
    [Fact]
    public void Update_FirstFrameInThePits_ShowsTheCard()
    {
        var tracker = new FirstRunTracker(alreadySeen: false);

        Assert.True(tracker.Update(isInPits: true, sessionTimeSeconds: 0));
        Assert.True(tracker.IsVisible);
        Assert.False(tracker.IsSeen);
    }

    [Fact]
    public void Update_AlreadySeen_NeverShowsTheCard()
    {
        var tracker = new FirstRunTracker(alreadySeen: true);

        Assert.False(tracker.Update(isInPits: true, sessionTimeSeconds: 0));
        Assert.False(tracker.Update(isInPits: true, sessionTimeSeconds: 10));
    }

    [Fact]
    public void Update_PlayerIsOutOnTrack_ShowsNothing()
    {
        // Launching the overlay mid-session: never interrupt a moving car.
        var tracker = new FirstRunTracker(alreadySeen: false);

        Assert.False(tracker.Update(isInPits: false, sessionTimeSeconds: 812.4));
    }

    [Fact]
    public void Update_AfterTheDriverLeavesThePits_NeverComesBack()
    {
        // The safety rule: a mid-race stop must not put a card over the panels
        // the driver is reading to decide what to do at that stop.
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        tracker.Update(isInPits: false, sessionTimeSeconds: 5);

        Assert.False(tracker.Update(isInPits: true, sessionTimeSeconds: 600));
        Assert.False(tracker.IsVisible);
    }

    [Fact]
    public void Update_DrivingOutWithoutDismissing_LeavesItOwedForNextLaunch()
    {
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        tracker.Update(isInPits: false, sessionTimeSeconds: 5);

        Assert.False(tracker.IsSeen);
    }

    [Fact]
    public void Update_LeftOnScreenPastTheAutoDismiss_CountsAsRead()
    {
        var tracker = new FirstRunTracker(alreadySeen: false);
        var time = 0.0;

        // A second a frame, well inside the gap clamp.
        for (var i = 0; i < 40; i++)
        {
            tracker.Update(isInPits: true, sessionTimeSeconds: time);
            time += 1;
        }

        Assert.True(tracker.IsSeen);
        Assert.False(tracker.IsVisible);
    }

    [Fact]
    public void Update_JustUnderTheAutoDismiss_IsStillVisible()
    {
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        Assert.True(tracker.Update(isInPits: true, sessionTimeSeconds: 29.9));
        Assert.False(tracker.IsSeen);
    }

    [Fact]
    public void Update_AFrameGapLongerThanTheClamp_DoesNotCountAsReadingTime()
    {
        // A paused sim or a session change jumps session time; that isn't the
        // driver sitting there reading the card.
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        tracker.Update(isInPits: true, sessionTimeSeconds: 3600);

        Assert.Equal(0, tracker.VisibleSeconds);
        Assert.True(tracker.IsVisible);
    }

    [Fact]
    public void Update_SessionTimeGoingBackwards_DoesNotCountAsReadingTime()
    {
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 500);

        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        Assert.Equal(0, tracker.VisibleSeconds);
    }

    [Fact]
    public void Suspend_ThenAFrame_PutsTheCardBack()
    {
        // The sim closing shouldn't spend the one showing the card gets.
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        Assert.False(tracker.Suspend());
        Assert.True(tracker.Update(isInPits: true, sessionTimeSeconds: 1));
        Assert.False(tracker.IsSeen);
    }

    [Fact]
    public void Dismiss_HidesTheCardPermanently()
    {
        var tracker = new FirstRunTracker(alreadySeen: false);
        tracker.Update(isInPits: true, sessionTimeSeconds: 0);

        tracker.Dismiss();

        Assert.True(tracker.IsSeen);
        Assert.False(tracker.IsVisible);
        Assert.False(tracker.Update(isInPits: true, sessionTimeSeconds: 1));
    }
}
