using System.Windows;

namespace SafeKeyboard.Views;

/// <summary>
/// Interaction logic for BlackWindow.xaml
/// </summary>
public partial class BlackWindow : Window
{
    public BlackWindow()
    {
        InitializeComponent();

        // Prevent standard window interactions
        this.PreviewKeyDown += (s, e) => e.Handled = true;
        this.PreviewKeyUp += (s, e) => e.Handled = true;
        this.Closing += (s, e) => e.Cancel = true; // Prevent closing via X button
    }

    protected override void OnStateChanged(EventArgs e)
    {
        // Prevent minimization
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }
        base.OnStateChanged(e);
    }
}