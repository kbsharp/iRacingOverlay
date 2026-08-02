using IRacingOverlay.Core.Hotkeys;

namespace IRacingOverlay.Core.Tests.Hotkeys;

public class HotkeyBindingTests
{
    private const int VkF9 = 0x78;
    private const int VkA = 0x41;
    private const int VkOemSemicolon = 0xBA;

    [Theory]
    [InlineData("Ctrl+Alt+F9")]
    [InlineData("ctrl+alt+f9")]
    [InlineData("Alt+Ctrl+F9")]
    [InlineData("Control + Alt + F9")]
    public void TryParse_accepts_any_order_case_and_spelling(string chord)
    {
        Assert.True(HotkeyBinding.TryParse(chord, out var binding));
        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, binding.Modifiers);
        Assert.Equal(VkF9, binding.VirtualKey);
    }

    [Fact]
    public void ToString_writes_modifiers_in_a_fixed_order()
    {
        Assert.True(HotkeyBinding.TryParse("Win+Shift+Alt+Ctrl+A", out var binding));
        Assert.Equal("Ctrl+Alt+Shift+Win+A", binding.ToString());
    }

    [Fact]
    public void Parsing_a_chord_it_wrote_gives_the_same_binding()
    {
        var original = new HotkeyBinding(
            HotkeyModifiers.Control | HotkeyModifiers.Shift, VkF9);

        Assert.True(HotkeyBinding.TryParse(original.ToString(), out var round));
        Assert.Equal(original, round);
    }

    // A bare key registered system-wide takes it from every other program,
    // including iRacing's own F-key black boxes.
    [Theory]
    [InlineData("F9")]
    [InlineData("A")]
    public void A_chord_with_no_modifier_is_rejected(string chord)
        => Assert.False(HotkeyBinding.TryParse(chord, out _));

    // Shift is a fine addition and a poor holder: Shift+A globally would cost
    // the user every capital A they type.
    [Fact]
    public void Shift_alone_does_not_hold_a_chord()
    {
        Assert.False(HotkeyBinding.TryParse("Shift+A", out _));
        Assert.False(new HotkeyBinding(HotkeyModifiers.Shift, VkA).IsValid);
    }

    [Theory]
    [InlineData(HotkeyModifiers.Control)]
    [InlineData(HotkeyModifiers.Alt)]
    [InlineData(HotkeyModifiers.Windows)]
    public void Any_one_of_ctrl_alt_or_win_holds_a_chord(HotkeyModifiers modifier)
        => Assert.True(new HotkeyBinding(modifier, VkA).IsValid);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Alt")]              // modifiers with no key
    [InlineData("Ctrl+A+B")]              // two keys is not a chord Windows registers
    [InlineData("Ctrl+Ctrl+A")]           // malformed rather than a no-op
    [InlineData("Ctrl+Nonsense")]
    public void TryParse_rejects_what_cannot_be_registered(string? chord)
        => Assert.False(HotkeyBinding.TryParse(chord, out _));

    // Layout-dependent OEM keys are excluded on purpose: VK_OEM_1 is ';' on a US
    // keyboard and 'ü' on a German one, so a name for it would be a lie
    // somewhere.
    [Fact]
    public void Punctuation_keys_are_not_bindable()
        => Assert.False(new HotkeyBinding(HotkeyModifiers.Control, VkOemSemicolon).IsValid);

    // Alt+Tab and Ctrl+Shift+Esc belong to Windows; a chord that took one of
    // their neighbours would be worse than one that failed to register.
    [Theory]
    [InlineData(0x09)]  // VK_TAB
    [InlineData(0x1B)]  // VK_ESCAPE
    public void Tab_and_escape_are_not_bindable(int virtualKey)
        => Assert.False(new HotkeyBinding(HotkeyModifiers.Control, virtualKey).IsValid);

    [Fact]
    public void An_invalid_binding_renders_as_nothing_rather_than_half_a_chord()
        => Assert.Equal(string.Empty, new HotkeyBinding(HotkeyModifiers.None, VkF9).ToString());

    [Theory]
    [InlineData("Ctrl+F24")]
    [InlineData("Ctrl+Num7")]
    [InlineData("Alt+PageDown")]
    [InlineData("Win+Space")]
    [InlineData("Ctrl+Alt+NumDivide")]
    [InlineData("Ctrl+Alt+0")]
    public void The_bindable_set_covers_the_keys_a_wheel_or_keypad_sends(string chord)
        => Assert.True(HotkeyBinding.TryParse(chord, out _));
}
