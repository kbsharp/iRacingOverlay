using IRacingOverlay.Core.Hotkeys;
using IRacingOverlay.Core.Settings;

namespace IRacingOverlay.Core.Tests.Hotkeys;

public class HotkeyMapTests
{
    private static HotkeyBinding Chord(string text)
    {
        Assert.True(HotkeyBinding.TryParse(text, out var binding));
        return binding;
    }

    [Fact]
    public void With_assigns_a_chord_to_an_action()
    {
        var map = HotkeyMap.With(null, HotkeyActions.AllWidgets, Chord("Ctrl+Alt+F9"));

        Assert.Equal("Ctrl+Alt+F9", map[HotkeyActions.AllWidgets]);
    }

    [Fact]
    public void With_writes_the_canonical_spelling_whatever_was_handed_in()
    {
        var map = HotkeyMap.With(null, HotkeyActions.AllWidgets, Chord("alt+ctrl+f9"));

        Assert.Equal("Ctrl+Alt+F9", map[HotkeyActions.AllWidgets]);
    }

    // Windows hands WM_HOTKEY to one registration, so a map holding a chord
    // twice has a lie in it. The previous owner loses it, visibly.
    [Fact]
    public void Assigning_a_chord_takes_it_from_whoever_had_it()
    {
        var map = HotkeyMap.With(null, HotkeyActions.AllWidgets, Chord("Ctrl+Alt+F9"));
        map = HotkeyMap.With(map, WidgetIds.Standings, Chord("Ctrl+Alt+F9"));

        Assert.False(map.ContainsKey(HotkeyActions.AllWidgets));
        Assert.Equal("Ctrl+Alt+F9", map[WidgetIds.Standings]);
    }

    [Fact]
    public void Reassigning_an_action_leaves_the_other_actions_alone()
    {
        var map = HotkeyMap.With(null, HotkeyActions.AllWidgets, Chord("Ctrl+Alt+F9"));
        map = HotkeyMap.With(map, WidgetIds.Relative, Chord("Ctrl+Alt+F10"));
        map = HotkeyMap.With(map, WidgetIds.Relative, Chord("Ctrl+Alt+F11"));

        Assert.Equal("Ctrl+Alt+F9", map[HotkeyActions.AllWidgets]);
        Assert.Equal("Ctrl+Alt+F11", map[WidgetIds.Relative]);
    }

    [Fact]
    public void With_null_clears_the_binding()
    {
        var map = HotkeyMap.With(null, HotkeyActions.AllWidgets, Chord("Ctrl+Alt+F9"));
        map = HotkeyMap.With(map, HotkeyActions.AllWidgets, null);

        Assert.Empty(map);
    }

    [Fact]
    public void With_an_unregisterable_chord_clears_rather_than_stores_it()
    {
        var map = HotkeyMap.With(null, HotkeyActions.AllWidgets, Chord("Ctrl+Alt+F9"));
        map = HotkeyMap.With(map, HotkeyActions.AllWidgets, new HotkeyBinding(HotkeyModifiers.None, 0x78));

        Assert.Empty(map);
    }

    [Fact]
    public void TryGet_parses_what_the_map_holds()
    {
        var map = HotkeyMap.With(null, WidgetIds.Fuel, Chord("Ctrl+Shift+F5"));

        Assert.True(HotkeyMap.TryGet(map, WidgetIds.Fuel, out var binding));
        Assert.Equal(Chord("Ctrl+Shift+F5"), binding);
    }

    [Fact]
    public void TryGet_finds_nothing_for_an_unbound_action()
        => Assert.False(HotkeyMap.TryGet(new Dictionary<string, string>(), WidgetIds.Fuel, out _));

    [Fact]
    public void Sanitize_keeps_a_usable_chord_and_canonicalises_it()
    {
        var sanitized = HotkeyMap.Sanitize(new Dictionary<string, string>
        {
            [HotkeyActions.AllWidgets] = "alt +ctrl+ f9",
        });

        Assert.Equal("Ctrl+Alt+F9", sanitized[HotkeyActions.AllWidgets]);
    }

    [Theory]
    [InlineData("F9")]              // no modifier
    [InlineData("Shift+F9")]        // shift alone
    [InlineData("Ctrl+Nonsense")]
    [InlineData("")]
    public void Sanitize_drops_a_chord_that_cannot_be_registered(string chord)
    {
        var sanitized = HotkeyMap.Sanitize(new Dictionary<string, string>
        {
            [HotkeyActions.AllWidgets] = chord,
        });

        Assert.Empty(sanitized);
    }

    [Fact]
    public void Sanitize_drops_an_action_this_build_does_not_have()
    {
        var sanitized = HotkeyMap.Sanitize(new Dictionary<string, string>
        {
            ["SetupWindow"] = "Ctrl+Alt+F9",
        });

        Assert.Empty(sanitized);
    }

    // Only a hand-edited file can hold a duplicate, so the rule just has to be
    // deterministic: the action listed first wins.
    [Fact]
    public void Sanitize_keeps_one_owner_of_a_duplicated_chord()
    {
        var sanitized = HotkeyMap.Sanitize(new Dictionary<string, string>
        {
            [WidgetIds.Standings] = "Ctrl+Alt+F9",
            [HotkeyActions.AllWidgets] = "ctrl+alt+f9",
        });

        Assert.Equal("Ctrl+Alt+F9", Assert.Contains(HotkeyActions.AllWidgets, sanitized));
        Assert.False(sanitized.ContainsKey(WidgetIds.Standings));
    }

    [Fact]
    public void Sanitize_of_nothing_is_empty_rather_than_null()
        => Assert.Empty(HotkeyMap.Sanitize(null));
}
