namespace IRacingOverlay.Core.Hotkeys;

/// <summary>
/// The action-to-chord map persisted in <c>OverlaySettings.Hotkeys</c>, and the
/// two operations on it that carry a rule worth testing.
///
/// The map is stored as strings rather than <see cref="HotkeyBinding"/> values
/// so the settings file stays readable and hand-editable (<c>"AllWidgets":
/// "Ctrl+Alt+F9"</c>) without a JSON converter. Everything that reads it goes
/// through <see cref="TryGet"/>, which parses and validates, so an unusable
/// chord in the file behaves exactly like no chord at all.
/// </summary>
public static class HotkeyMap
{
    /// <summary>
    /// The parsed, valid binding for an action, if it has one.
    /// </summary>
    public static bool TryGet(
        IReadOnlyDictionary<string, string>? map, string action, out HotkeyBinding binding)
    {
        binding = default;

        return map is not null
               && map.TryGetValue(action, out var chord)
               && HotkeyBinding.TryParse(chord, out binding);
    }

    /// <summary>
    /// Assigns a chord to an action, or clears it (<paramref name="binding"/>
    /// null or invalid).
    ///
    /// Assigning also <b>removes that chord from any other action</b>. One chord
    /// can only ever fire one thing - Windows hands a <c>WM_HOTKEY</c> to a
    /// single registration - so a map holding it twice is a map with a lie in
    /// it. Taking it from the previous owner is what every keybinding UI does,
    /// and it's visible: the row it left goes blank in front of the user.
    /// </summary>
    public static IReadOnlyDictionary<string, string> With(
        IReadOnlyDictionary<string, string>? current, string action, HotkeyBinding? binding)
    {
        var updated = current is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string>(current);

        if (binding is not { IsValid: true } assigned)
        {
            updated.Remove(action);
            return updated;
        }

        var chord = assigned.ToString();

        foreach (var owner in updated.Where(pair => Holds(pair.Value, assigned)).Select(pair => pair.Key).ToList())
        {
            updated.Remove(owner);
        }

        updated[action] = chord;
        return updated;
    }

    /// <summary>
    /// Drops everything unusable from a loaded map: unknown actions, chords that
    /// don't parse or aren't safe to register, and duplicates. Surviving chords
    /// are rewritten canonically, so the file settles on one spelling.
    ///
    /// Duplicates shouldn't exist - <see cref="With"/> is the only writer and it
    /// prevents them - so this is the hand-edited-file guard. The winner is the
    /// action that comes first in <see cref="HotkeyActions.All"/>, which makes
    /// the outcome deterministic rather than dictionary-order.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Sanitize(
        IReadOnlyDictionary<string, string>? raw)
    {
        var sanitized = new Dictionary<string, string>();

        if (raw is null || raw.Count == 0)
        {
            return sanitized;
        }

        var taken = new HashSet<string>(StringComparer.Ordinal);

        foreach (var action in HotkeyActions.All)
        {
            if (!raw.TryGetValue(action, out var chord)
                || !HotkeyBinding.TryParse(chord, out var binding))
            {
                continue;
            }

            var canonical = binding.ToString();
            if (taken.Add(canonical))
            {
                sanitized[action] = canonical;
            }
        }

        return sanitized;
    }

    private static bool Holds(string chord, HotkeyBinding binding)
        => HotkeyBinding.TryParse(chord, out var parsed) && parsed == binding;
}
