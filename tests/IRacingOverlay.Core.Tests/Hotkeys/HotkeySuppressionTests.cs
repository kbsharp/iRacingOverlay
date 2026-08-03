using IRacingOverlay.Core.Hotkeys;
using IRacingOverlay.Core.Settings;

namespace IRacingOverlay.Core.Tests.Hotkeys;

public class HotkeySuppressionTests
{
    private static HotkeySuppression Create() => new(WidgetIds.All);

    [Fact]
    public void Nothing_is_suppressed_until_a_key_is_pressed()
    {
        var suppression = Create();

        Assert.All(WidgetIds.All, id => Assert.False(suppression.IsSuppressed(id)));
    }

    [Fact]
    public void The_all_widgets_key_clears_the_screen()
    {
        var suppression = Create();

        Assert.True(suppression.Toggle(HotkeyActions.AllWidgets));

        Assert.All(WidgetIds.All, id => Assert.True(suppression.IsSuppressed(id)));
    }

    [Fact]
    public void Pressing_the_all_widgets_key_again_brings_the_screen_back()
    {
        var suppression = Create();

        suppression.Toggle(HotkeyActions.AllWidgets);
        suppression.Toggle(HotkeyActions.AllWidgets);

        Assert.All(WidgetIds.All, id => Assert.False(suppression.IsSuppressed(id)));
    }

    [Fact]
    public void A_widget_key_hides_that_widget_alone()
    {
        var suppression = Create();

        Assert.True(suppression.Toggle(WidgetIds.Standings));

        Assert.True(suppression.IsSuppressed(WidgetIds.Standings));
        Assert.False(suppression.IsSuppressed(WidgetIds.Relative));
    }

    [Fact]
    public void A_widget_key_pressed_twice_puts_it_back()
    {
        var suppression = Create();

        suppression.Toggle(WidgetIds.Standings);
        suppression.Toggle(WidgetIds.Standings);

        Assert.False(suppression.IsSuppressed(WidgetIds.Standings));
    }

    // Otherwise the press changes nothing visible, which reads as a broken key.
    [Fact]
    public void A_widget_key_pressed_while_everything_is_hidden_brings_back_that_one()
    {
        var suppression = Create();

        suppression.Toggle(HotkeyActions.AllWidgets);
        suppression.Toggle(WidgetIds.Relative);

        Assert.False(suppression.IsSuppressed(WidgetIds.Relative));
        Assert.All(
            WidgetIds.All.Where(id => id != WidgetIds.Relative),
            id => Assert.True(suppression.IsSuppressed(id)));
    }

    // At speed that key means "get it off my screen". A panic key that put the
    // standings back entering a chicane would be the wrong way round.
    [Fact]
    public void The_all_widgets_key_clears_a_partly_hidden_screen_rather_than_revealing()
    {
        var suppression = Create();

        suppression.Toggle(WidgetIds.Radar);
        suppression.Toggle(HotkeyActions.AllWidgets);

        Assert.All(WidgetIds.All, id => Assert.True(suppression.IsSuppressed(id)));
    }

    // From a blank screen one press restores all of it - a driver hunting for a
    // second key to finish the job is a driver looking at the wrong thing.
    [Fact]
    public void The_all_widgets_key_also_clears_individual_hides()
    {
        var suppression = Create();

        suppression.Toggle(WidgetIds.Radar);
        suppression.Toggle(HotkeyActions.AllWidgets);   // hides everything
        suppression.Toggle(HotkeyActions.AllWidgets);   // and brings everything back

        Assert.All(WidgetIds.All, id => Assert.False(suppression.IsSuppressed(id)));
    }

    [Fact]
    public void An_action_this_build_does_not_have_changes_nothing()
    {
        var suppression = Create();

        Assert.False(suppression.Toggle("SetupWindow"));
        Assert.False(suppression.IsSuppressed("SetupWindow"));
        Assert.All(WidgetIds.All, id => Assert.False(suppression.IsSuppressed(id)));
    }
}
