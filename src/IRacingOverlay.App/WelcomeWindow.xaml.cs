using System.Windows;
using System.Windows.Input;

namespace IRacingOverlay.App;

/// <summary>
/// The one-time welcome card: borderless, transparent, always on top, and -
/// unlike every widget - centred rather than parked in a corner. Drag it with
/// the left mouse button if it's covering something; the "Got it" button on the
/// card is what dismisses it.
///
/// Its position is deliberately not persisted. The card is shown once and then
/// never again, so there is nothing about where it sat that is worth
/// remembering; it re-centres itself whenever it appears or the UI scale
/// changes its size.
/// </summary>
public partial class WelcomeWindow : Window
{
    public WelcomeWindow()
    {
        InitializeComponent();

        // Three hooks for one job: the size isn't known until layout has run
        // (so Loaded/SizeChanged), and the window is shown and hidden by the
        // composition root rather than only at startup (so IsVisibleChanged).
        Loaded += (_, _) => CenterOnScreen();
        SizeChanged += (_, _) => CenterOnScreen();
        IsVisibleChanged += (_, _) => CenterOnScreen();
    }

    /// <summary>Centres on the primary display's work area - the screen the sim
    /// is on in every setup this app is built for, and the one place a card
    /// meant to be read belongs.</summary>
    private void CenterOnScreen()
    {
        if (!IsVisible || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var area = SystemParameters.WorkArea;
        Left = area.Left + ((area.Width - ActualWidth) / 2);
        Top = area.Top + ((area.Height - ActualHeight) / 2);
    }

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
