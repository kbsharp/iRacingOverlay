using System.Windows;
using System.Windows.Input;
using IRacingOverlay.Core.Hotkeys;
// UseWindowsForms is on for the tray icon, so both of these exist in the two
// SDKs' global usings - see CLAUDE.md. This file means the WPF ones.
using Button = System.Windows.Controls.Button;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace IRacingOverlay.App.Controls;

/// <summary>
/// The button in the settings window that a hotkey is set on: click it, press
/// the chord, and it holds it.
///
/// Recorded rather than picked from two dropdowns because a chord is something
/// the hand knows before the eye does - the question the driver is answering is
/// "is this comfortable to hit blind", and only pressing it answers that.
///
/// Everything about a key press that WPF makes awkward is handled here so the
/// settings window's markup stays one line per row:
/// <list type="bullet">
/// <item>Alt combinations arrive as <see cref="Key.System"/> with the real key
/// on <see cref="KeyEventArgs.SystemKey"/>.</item>
/// <item>Every press is swallowed while recording, or Alt would open a menu,
/// Tab would move the focus and Space would re-click this button.</item>
/// <item>A chord Windows won't take (see <see cref="HotkeyBinding"/>) is
/// <b>rejected in place</b> rather than stored - the button says what's missing
/// and keeps listening, so the user finds out here instead of by pressing a key
/// mid-race that does nothing.</item>
/// </list>
/// </summary>
public sealed class HotkeyRecorder : Button
{
    /// <summary>The chord this row holds, or null for unbound. Two-way by
    /// default: the whole control is an editor for this one value.</summary>
    public static readonly DependencyProperty ChordProperty = DependencyProperty.Register(
        nameof(Chord),
        typeof(HotkeyBinding?),
        typeof(HotkeyRecorder),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((HotkeyRecorder)d).UpdateDisplay()));

    /// <summary>Whether this button is currently waiting for a key. Drives the
    /// listening-for-a-key highlight in the template.</summary>
    public static readonly DependencyProperty IsRecordingProperty = DependencyProperty.Register(
        nameof(IsRecording),
        typeof(bool),
        typeof(HotkeyRecorder),
        new PropertyMetadata(false, (d, _) => ((HotkeyRecorder)d).UpdateDisplay()));

    // Pressed on the way to every chord, so none of them can be the chord.
    private static readonly HashSet<Key> ModifierOnlyKeys =
    [
        Key.LeftCtrl, Key.RightCtrl,
        Key.LeftAlt, Key.RightAlt,
        Key.LeftShift, Key.RightShift,
        Key.LWin, Key.RWin,
    ];

    private bool _rejected;

    public HotkeyRecorder()
    {
        Focusable = true;
        UpdateDisplay();
    }

    public HotkeyBinding? Chord
    {
        get => (HotkeyBinding?)GetValue(ChordProperty);
        set => SetValue(ChordProperty, value);
    }

    public bool IsRecording
    {
        get => (bool)GetValue(IsRecordingProperty);
        private set => SetValue(IsRecordingProperty, value);
    }

    protected override void OnClick()
    {
        base.OnClick();

        _rejected = false;
        IsRecording = true;
        Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!IsRecording)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        // Nothing gets past here: while this button is listening it owns the
        // keyboard, including the keys WPF would otherwise act on itself.
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (ModifierOnlyKeys.Contains(key))
        {
            return;
        }

        // Escape isn't bindable (Windows owns its neighbourhood), which leaves it
        // free to mean "never mind".
        if (key == Key.Escape)
        {
            Stop();
            return;
        }

        var binding = new HotkeyBinding(
            ToHotkeyModifiers(Keyboard.Modifiers),
            KeyInterop.VirtualKeyFromKey(key));

        if (!binding.IsValid)
        {
            _rejected = true;
            UpdateDisplay();
            return;
        }

        Chord = binding;
        Stop();
    }

    /// <summary>Clicking elsewhere abandons the recording - the same as Escape,
    /// and the thing a user does when they've changed their mind.</summary>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        Stop();
    }

    private static HotkeyModifiers ToHotkeyModifiers(ModifierKeys modifiers)
    {
        var result = HotkeyModifiers.None;

        if (modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control))
        {
            result |= HotkeyModifiers.Control;
        }

        if (modifiers.HasFlag(System.Windows.Input.ModifierKeys.Alt))
        {
            result |= HotkeyModifiers.Alt;
        }

        if (modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift))
        {
            result |= HotkeyModifiers.Shift;
        }

        if (modifiers.HasFlag(System.Windows.Input.ModifierKeys.Windows))
        {
            result |= HotkeyModifiers.Windows;
        }

        return result;
    }

    private void Stop()
    {
        _rejected = false;
        IsRecording = false;
    }

    private void UpdateDisplay()
    {
        Content = IsRecording
            ? _rejected ? "Hold Ctrl, Alt or Win" : "Press a key…"
            : Chord?.ToString() is { Length: > 0 } chord ? chord : "Not set";
    }
}
