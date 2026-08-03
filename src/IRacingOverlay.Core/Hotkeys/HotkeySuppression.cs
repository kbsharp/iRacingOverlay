namespace IRacingOverlay.Core.Hotkeys;

/// <summary>
/// Which widgets a hotkey press is currently holding off the screen.
///
/// <b>Deliberately not persisted.</b> A hotkey hide is a momentary thing - out
/// of the way through a chicane, back on the straight - not a preference, and
/// the per-widget checkboxes in the tray and the settings window already own
/// "I don't want the radar". Writing it to the settings file would also mean an
/// app quit while hidden comes back with a blank screen and no way to tell
/// whether it's broken, which is the worst first thirty seconds this app could
/// offer. So this lives for the lifetime of the process and starts empty.
///
/// It sits alongside <c>WidgetVisibility.ShouldShow</c> rather than inside it:
/// that answers "does the user want this widget, and is the sim up", and this
/// answers "is it being held off right now" - two independent switches, kept
/// apart so neither can silently overwrite the other.
/// </summary>
public sealed class HotkeySuppression
{
    private readonly IReadOnlyList<string> _widgetIds;
    private readonly HashSet<string> _suppressed = new(StringComparer.Ordinal);
    private bool _all;

    /// <param name="widgetIds">Every widget a hotkey can reach. Needed because
    /// un-hiding one widget out of an all-hidden screen has to know what the
    /// others were.</param>
    public HotkeySuppression(IReadOnlyList<string> widgetIds) => _widgetIds = widgetIds;

    /// <summary>Whether a hotkey is currently holding this widget off screen.
    /// Unknown widget ids are never suppressed.</summary>
    public bool IsSuppressed(string widgetId) => _all || _suppressed.Contains(widgetId);

    /// <summary>
    /// Applies a press of the hotkey bound to <paramref name="action"/>. Returns
    /// false for an action this doesn't handle, so the caller can skip the
    /// re-apply pass.
    ///
    /// Three cases, and the third is the one that needs stating:
    /// <list type="bullet">
    /// <item><see cref="HotkeyActions.AllWidgets"/> hides everything, and from a
    /// blank screen one press brings <b>everything</b> back - including widgets
    /// that were individually hidden first. A driver hunting for a second key to
    /// finish the job is a driver looking at the wrong thing. Note it clears the
    /// screen from a <i>partly</i> hidden one too, rather than revealing: at
    /// speed that key means "get it off my screen", and a panic key that put the
    /// standings back entering a chicane would be the wrong way round.</item>
    /// <item>A single widget toggles on its own.</item>
    /// <item>A single widget pressed while <i>everything</i> is hidden brings
    /// back that one and leaves the rest hidden - otherwise the press would
    /// change nothing visible, which reads as a broken key.</item>
    /// </list>
    /// </summary>
    public bool Toggle(string action)
    {
        if (action == HotkeyActions.AllWidgets)
        {
            if (_all)
            {
                _all = false;
                _suppressed.Clear();
            }
            else
            {
                _all = true;
            }

            return true;
        }

        if (!_widgetIds.Contains(action))
        {
            return false;
        }

        if (_all)
        {
            _all = false;
            _suppressed.Clear();

            foreach (var id in _widgetIds.Where(id => id != action))
            {
                _suppressed.Add(id);
            }

            return true;
        }

        if (!_suppressed.Remove(action))
        {
            _suppressed.Add(action);
        }

        return true;
    }
}
