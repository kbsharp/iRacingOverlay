namespace IRacingOverlay.Core.Hotkeys;

/// <summary>
/// One global hotkey: a set of modifiers plus a Win32 virtual-key code.
///
/// Written to and read from the settings file as a chord string
/// (<c>"Ctrl+Alt+F9"</c>), which is also what the settings window displays -
/// one representation, so what the user sees is what the file holds.
///
/// <b>At least one of Ctrl, Alt or Win is required.</b> These are registered
/// system-wide, so a bare <c>F9</c> would take F9 away from every program on the
/// machine including iRacing's own black box, and <c>Shift+A</c> would take a
/// capital A away from everywhere the user types. Shift is a fine addition to a
/// chord and a poor one on its own.
/// </summary>
public readonly record struct HotkeyBinding(HotkeyModifiers Modifiers, int VirtualKey)
{
    /// <summary>The modifiers that make a chord safe to register system-wide.
    /// Shift is deliberately absent - see the type remarks.</summary>
    private const HotkeyModifiers RequiredOneOf =
        HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Windows;

    /// <summary>Whether this chord can actually be bound: a supported key, and
    /// at least one of Ctrl/Alt/Win holding it.</summary>
    public bool IsValid
        => (Modifiers & RequiredOneOf) != HotkeyModifiers.None
           && HotkeyKeys.IsSupported(VirtualKey);

    /// <summary>
    /// Parses a chord string. Order-insensitive and case-insensitive on the way
    /// in (<c>"alt+ctrl+f9"</c> parses), canonical on the way out, so a
    /// hand-edited settings file is rewritten tidily on the next save.
    /// <c>Control</c>/<c>Ctrl</c> and <c>Windows</c>/<c>Win</c> are both accepted.
    /// Returns false for anything <see cref="IsValid"/> would reject, so a caller
    /// that got a binding out of here never has to check it again.
    /// </summary>
    public static bool TryParse(string? text, out HotkeyBinding binding)
    {
        binding = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        var virtualKey = 0;

        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries))
        {
            var part = raw.Trim();

            var modifier = ParseModifier(part);
            if (modifier != HotkeyModifiers.None)
            {
                // A chord naming the same modifier twice is malformed, not a
                // no-op: it came from something that wasn't this app.
                if ((modifiers & modifier) != HotkeyModifiers.None)
                {
                    return false;
                }

                modifiers |= modifier;
                continue;
            }

            // Two non-modifier keys is not a chord Windows can register.
            if (virtualKey != 0 || !HotkeyKeys.TryGetCode(part, out virtualKey))
            {
                return false;
            }
        }

        var parsed = new HotkeyBinding(modifiers, virtualKey);
        if (!parsed.IsValid)
        {
            return false;
        }

        binding = parsed;
        return true;
    }

    /// <summary>The canonical chord string: modifiers in Ctrl, Alt, Shift, Win
    /// order - the order Windows itself writes them - then the key. An invalid
    /// binding renders as an empty string rather than a half-chord.</summary>
    public override string ToString()
    {
        if (!IsValid)
        {
            return string.Empty;
        }

        var parts = new List<string>(5);

        if (Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Windows))
        {
            parts.Add("Win");
        }

        HotkeyKeys.TryGetName(VirtualKey, out var key);
        parts.Add(key);

        return string.Join('+', parts);
    }

    private static HotkeyModifiers ParseModifier(string part) => part.ToUpperInvariant() switch
    {
        "CTRL" or "CONTROL" => HotkeyModifiers.Control,
        "ALT" => HotkeyModifiers.Alt,
        "SHIFT" => HotkeyModifiers.Shift,
        "WIN" or "WINDOWS" => HotkeyModifiers.Windows,
        _ => HotkeyModifiers.None,
    };
}
