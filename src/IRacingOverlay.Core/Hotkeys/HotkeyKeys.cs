namespace IRacingOverlay.Core.Hotkeys;

/// <summary>
/// The keys that may carry a global hotkey, and the two-way map between a Win32
/// virtual-key code and the name written in the settings file.
///
/// Deliberately a fixed list rather than "whatever the keyboard produces":
/// <list type="bullet">
/// <item><b>Punctuation is excluded.</b> The OEM virtual-keys move between
/// layouts - <c>VK_OEM_1</c> is <c>;</c> on a US keyboard and <c>ü</c> on a
/// German one - so a name written on one machine would be a lie on another, and
/// the settings file is meant to be readable.</item>
/// <item><b>Tab and Escape are excluded.</b> Alt+Tab and Ctrl+Shift+Esc belong
/// to Windows; a hotkey that successfully took one of their neighbours would be
/// worse than one that failed to register.</item>
/// </list>
/// </summary>
public static class HotkeyKeys
{
    private static readonly Dictionary<int, string> NamesByCode = BuildNames();

    private static readonly Dictionary<string, int> CodesByName =
        NamesByCode.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether this virtual-key code can carry a hotkey.</summary>
    public static bool IsSupported(int virtualKey) => NamesByCode.ContainsKey(virtualKey);

    /// <summary>The settings-file name for a virtual-key code.</summary>
    public static bool TryGetName(int virtualKey, out string name)
        => NamesByCode.TryGetValue(virtualKey, out name!);

    /// <summary>The virtual-key code for a name. Case-insensitive, so a
    /// hand-edited <c>"ctrl+alt+f9"</c> still loads.</summary>
    public static bool TryGetCode(string? name, out int virtualKey)
    {
        if (name is null)
        {
            virtualKey = 0;
            return false;
        }

        return CodesByName.TryGetValue(name.Trim(), out virtualKey);
    }

    private static Dictionary<int, string> BuildNames()
    {
        var names = new Dictionary<int, string>();

        for (var i = 0; i < 26; i++)
        {
            names[0x41 + i] = ((char)('A' + i)).ToString();
        }

        for (var i = 0; i <= 9; i++)
        {
            names[0x30 + i] = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // F1-F24. Everything past F12 needs a keyboard that sends it, but they
        // are the safest chords on the machine precisely because nothing else
        // uses them.
        for (var i = 1; i <= 24; i++)
        {
            names[0x6F + i] = FormattableString.Invariant($"F{i}");
        }

        for (var i = 0; i <= 9; i++)
        {
            names[0x60 + i] = FormattableString.Invariant($"Num{i}");
        }

        names[0x6A] = "NumMultiply";
        names[0x6B] = "NumAdd";
        names[0x6D] = "NumSubtract";
        names[0x6E] = "NumDecimal";
        names[0x6F] = "NumDivide";

        names[0x20] = "Space";
        names[0x0D] = "Enter";
        names[0x08] = "Backspace";
        names[0x2D] = "Insert";
        names[0x2E] = "Delete";
        names[0x24] = "Home";
        names[0x23] = "End";
        names[0x21] = "PageUp";
        names[0x22] = "PageDown";
        names[0x25] = "Left";
        names[0x26] = "Up";
        names[0x27] = "Right";
        names[0x28] = "Down";

        return names;
    }
}
