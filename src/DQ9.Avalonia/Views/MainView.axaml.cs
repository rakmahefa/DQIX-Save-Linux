using Avalonia.Controls;

namespace DQ9.Avalonia.Views;

/// <summary>
/// Editor shell (menu, block selector, editor tabs, status bar).
/// Hosted by <see cref="MainWindow"/> on desktop and set directly as
/// <c>ISingleViewApplicationLifetime.MainView</c> in the browser head:
/// Avalonia.Browser has no windowing platform and refuses Window instances.
/// </summary>
public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }
}
