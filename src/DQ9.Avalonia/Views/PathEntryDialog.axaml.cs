using System.Threading.Tasks;
using Avalonia.Controls;

namespace DQ9.Avalonia.Views;

/// <summary>
/// Plan-B path entry for <see cref="MainWindow"/>: shown only when the
/// platform file picker itself cannot be opened (minimal Linux sessions
/// with neither xdg-desktop-portal nor the GTK fallback). The user types or
/// pastes the full path of the save file instead of getting a dead button.
/// </summary>
public partial class PathEntryDialog : Window
{
    /// <summary>XAML compiler requires a public parameterless constructor;
    /// real instantiation goes through <see cref="ShowAsync"/>.</summary>
    public PathEntryDialog()
    {
        InitializeComponent();
    }

    private PathEntryDialog(string title, string message, string confirmLabel, string placeholder)
    {
        InitializeComponent();
        Title = title;
        DataContext = new { Title = title, Message = message };
        PathBox.PlaceholderText = placeholder;
        ConfirmButton.Content = confirmLabel;
        ConfirmButton.Click += (_, _) => Close(PathBox.Text);
        CancelButton.Click += (_, _) => Close(null);
    }

    /// <summary>Shows the dialog modally; returns the trimmed path, or null
    /// when the entry is empty or the dialog was cancelled.</summary>
    public static async Task<string?> ShowAsync(Window owner, string title, string message,
        string confirmLabel, string placeholder)
    {
        var dialog = new PathEntryDialog(title, message, confirmLabel, placeholder);
        var result = await dialog.ShowDialog<string?>(owner);
        return string.IsNullOrWhiteSpace(result) ? null : result.Trim();
    }
}
