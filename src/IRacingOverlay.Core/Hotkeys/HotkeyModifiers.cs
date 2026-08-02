namespace IRacingOverlay.Core.Hotkeys;

/// <summary>
/// The modifier keys a global hotkey can carry.
///
/// The values are deliberately Win32's <c>MOD_*</c> constants, so the App's
/// <c>RegisterHotKey</c> call is a cast rather than a translation table. Core
/// still owns the type: nothing here needs a Windows target framework, and the
/// binding has to round-trip through the settings file, which is Core's job.
/// </summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x1,
    Control = 0x2,
    Shift = 0x4,
    Windows = 0x8,
}
