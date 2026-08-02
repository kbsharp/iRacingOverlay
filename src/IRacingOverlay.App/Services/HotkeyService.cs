using System.Runtime.InteropServices;
using System.Windows.Interop;
using IRacingOverlay.Core.Hotkeys;
using IRacingOverlay.Core.Settings;

namespace IRacingOverlay.App.Services;

/// <summary>One binding Windows refused, and the chord it refused.</summary>
/// <param name="Action">The <see cref="HotkeyActions"/> key it was for.</param>
/// <param name="Chord">The chord as the user wrote it, for the message.</param>
/// <param name="AlreadyTaken">True when another program owns the chord
/// (<c>ERROR_HOTKEY_ALREADY_REGISTERED</c>) rather than the call failing for
/// some other reason - the difference decides what the user is told to do.</param>
public sealed record HotkeyFailure(string Action, string Chord, bool AlreadyTaken);

/// <summary>
/// Registers the user's global hotkeys with Windows and raises
/// <see cref="Pressed"/> when one fires.
///
/// These are <c>RegisterHotKey</c> hotkeys, which is the only kind that works
/// while iRacing has the foreground: WPF's own <c>InputBinding</c>s need the
/// focus, and the overlay windows never have it. That call needs a window to
/// deliver <c>WM_HOTKEY</c> to, so this owns a <b>message-only</b> window - one
/// with <c>HWND_MESSAGE</c> as its parent, which Windows never shows, never
/// gives focus, and never puts in the taskbar. The alternative would be hanging
/// the hook off a widget window, and widget windows come and go.
///
/// Registration is <b>system-wide and exclusive</b>: only one program can hold a
/// chord, and the loser is told no. That is why every failure comes back to the
/// caller (see <see cref="Apply"/>) instead of being logged and forgotten - a
/// hotkey that silently does nothing is indistinguishable from a broken app.
///
/// Keyboard only, deliberately. A wheel button is joystick input and never
/// reaches <c>RegisterHotKey</c>; binding one needs the sim's own button
/// telemetry, which is a different mechanism and a later job.
///
/// UI-thread only, like the window it owns.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int ErrorHotkeyAlreadyRegistered = 1409;

    /// <summary>Stops a held-down key from repeating the toggle at the keyboard's
    /// repeat rate - which for a show/hide would strobe the overlay.</summary>
    private const uint ModNoRepeat = 0x4000;

    private static readonly IntPtr HwndMessage = new(-3);

    // Registration id -> action. Ids are ours to choose (1..0xBFFF for an
    // application); the index into the action list is as good as any.
    private readonly Dictionary<int, string> _actionsById = [];

    // What is currently registered, so a settings change that doesn't touch the
    // hotkeys doesn't tear down and rebuild them - ApplySettings runs on every
    // scale drag and every widget toggle.
    private Dictionary<string, string> _registered = [];

    private HwndSource? _source;
    private bool _suspended;
    private bool _disposed;

    /// <summary>Raised on the UI thread with the <see cref="HotkeyActions"/> key
    /// whose chord was pressed.</summary>
    public event EventHandler<string>? Pressed;

    /// <summary>
    /// Makes the registered hotkeys match <paramref name="settings"/>, and
    /// returns whatever Windows refused.
    ///
    /// A no-op (and an empty list) when the bindings are unchanged, which is the
    /// common case - so the caller can hand every settings change to this
    /// without re-taking chords from other programs, and can treat a non-empty
    /// result as news worth telling the user rather than a repeat.
    /// </summary>
    public IReadOnlyList<HotkeyFailure> Apply(OverlaySettings settings)
    {
        var desired = HotkeyActions.All
            .Where(action => settings.Hotkeys.ContainsKey(action))
            .ToDictionary(action => action, action => settings.Hotkeys[action]);

        if (_disposed || _suspended || Unchanged(desired))
        {
            return [];
        }

        Unregister();
        _registered = desired;

        if (desired.Count == 0)
        {
            return [];
        }

        var handle = EnsureWindow();
        if (handle == IntPtr.Zero)
        {
            return [];
        }

        var failures = new List<HotkeyFailure>();
        var id = 0;

        foreach (var (action, chord) in desired)
        {
            id++;

            // Sanitized on load and on write, so this can only fail for a chord
            // that was valid when it was saved and isn't in this build.
            if (!HotkeyBinding.TryParse(chord, out var binding))
            {
                continue;
            }

            if (RegisterHotKey(handle, id, (uint)binding.Modifiers | ModNoRepeat, (uint)binding.VirtualKey))
            {
                _actionsById[id] = action;
                continue;
            }

            failures.Add(new HotkeyFailure(
                action, chord, Marshal.GetLastWin32Error() == ErrorHotkeyAlreadyRegistered));
        }

        return failures;
    }

    /// <summary>
    /// Hands every chord back to Windows until <see cref="Resume"/>.
    ///
    /// Called while the settings window is open, and it isn't a nicety: a chord
    /// this app holds is delivered to <i>this app</i> as a <c>WM_HOTKEY</c> and
    /// never reaches the focused window as a keystroke - so without this, the one
    /// combination you could never re-record in the key box is the one you had
    /// already bound. Nothing is lost by letting go: the settings window is open
    /// in the pits, which is exactly when a show/hide key has nothing to do.
    /// </summary>
    public void Suspend()
    {
        if (_suspended)
        {
            return;
        }

        _suspended = true;
        Unregister();
    }

    /// <summary>Takes the chords back, using whatever the settings now say -
    /// they were very likely edited while this was suspended. Returns the same
    /// refusals <see cref="Apply"/> would.</summary>
    public IReadOnlyList<HotkeyFailure> Resume(OverlaySettings settings)
    {
        if (!_suspended)
        {
            return [];
        }

        _suspended = false;

        // Nothing is registered any more, so the unchanged-check has to be told
        // that rather than compare against what was registered before.
        _registered = [];
        return Apply(settings);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unregister();

        _source?.RemoveHook(OnMessage);
        _source?.Dispose();
        _source = null;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private bool Unchanged(Dictionary<string, string> desired)
        => desired.Count == _registered.Count
           && desired.All(pair =>
               _registered.TryGetValue(pair.Key, out var chord) && chord == pair.Value);

    private IntPtr EnsureWindow()
    {
        if (_source is not null)
        {
            return _source.Handle;
        }

        try
        {
            _source = new HwndSource(
                classStyle: 0, style: 0, exStyle: 0,
                x: 0, y: 0, name: "IRacingOverlayHotkeys",
                parent: HwndMessage);

            _source.AddHook(OnMessage);
            return _source.Handle;
        }
        catch (Exception ex)
        {
            // Nothing else in the app depends on this window, so a failure here
            // costs the hotkeys and nothing else. Not retried: the desired set is
            // recorded as registered either way, so this logs once rather than on
            // every settings change for the rest of the session.
            UpdateService.Log($"Hotkey window could not be created: {ex}");
            _source = null;
            return IntPtr.Zero;
        }
    }

    private void Unregister()
    {
        if (_source is null)
        {
            _actionsById.Clear();
            return;
        }

        foreach (var id in _actionsById.Keys)
        {
            UnregisterHotKey(_source.Handle, id);
        }

        _actionsById.Clear();
    }

    private IntPtr OnMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmHotkey || !_actionsById.TryGetValue((int)wParam, out var action))
        {
            return IntPtr.Zero;
        }

        handled = true;
        Pressed?.Invoke(this, action);
        return IntPtr.Zero;
    }
}
