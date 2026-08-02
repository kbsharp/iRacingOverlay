using IRacingOverlay.Core.Settings;

namespace IRacingOverlay.Core.Hotkeys;

/// <summary>
/// What a hotkey can be bound to: the whole overlay at once, or one widget.
///
/// Every action but <see cref="AllWidgets"/> is a <see cref="WidgetIds"/> value,
/// so the same string keys the suppression state and the widget list. There is
/// no "show" and no "hide" - each action is a toggle, because the key is pressed
/// blind at 200kph and a driver who can't see the screen state can't pick the
/// right one of a pair.
/// </summary>
public static class HotkeyActions
{
    /// <summary>Show or hide every widget at once. The reason the feature
    /// exists: the standings are wanted on a straight and in the way through a
    /// chicane.</summary>
    public const string AllWidgets = "AllWidgets";

    /// <summary>Every bindable action, in the order the settings window lists
    /// them - the all-widgets toggle first, then one row per widget.</summary>
    public static IReadOnlyList<string> All { get; } = [AllWidgets, .. WidgetIds.All];

    /// <summary>Whether a string names an action this app knows how to perform.
    /// A settings file carrying anything else - a widget that has since been
    /// removed, a hand-typed key - is ignored rather than rejected.</summary>
    public static bool IsKnown(string? action) => action is not null && All.Contains(action);
}
