using System.Windows;
using System.Windows.Input;

namespace IRacingOverlay.App;

/// <summary>
/// The first-run welcome card. Draggable like a widget (it lands in the middle of
/// the primary screen, which won't suit everyone's rig), but it isn't one: it has
/// no view model, no settings entry, no tray toggle and no resize grip, because it
/// exists for about ten seconds once.
///
/// It carries no state of its own - <c>Core.Onboarding.FirstRunGate</c> owns when
/// it appears and when it's finished with, and the composition root listens to
/// <see cref="Dismissed"/>.
/// </summary>
public partial class WelcomeWindow : Window
{
    public WelcomeWindow()
    {
        InitializeComponent();
    }

    /// <summary>Raised when the user presses the button (or Enter - it's the
    /// default). The card has no other way out on purpose: an overlay window has
    /// no title bar, so there is no stray close button to lose it to.</summary>
    public event EventHandler? Dismissed;

    private void OnDismiss(object sender, RoutedEventArgs e) => Dismissed?.Invoke(this, EventArgs.Empty);

    private void OnDragWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // The button was released between the event and the DragMove call.
        }
    }
}
