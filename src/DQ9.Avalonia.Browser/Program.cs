using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DQ9.Avalonia;
using DQ9.Avalonia.ViewModels;
using DQ9.Avalonia.Views;

internal static class Program
{
    // Boots the shared Avalonia application inside the browser runtime.
    // The desktop entry point (Program.cs of DQ9.Avalonia) is not compiled
    // into this head: browser-wasm has no classic desktop lifetime, and
    // Avalonia.Browser refuses Window instances altogether.
    private static Task Main(string[] args) => BuildAvaloniaApp()
        .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .WithInterFont()
            .AfterSetup(_ =>
            {
                // App.axaml.cs only loads styles/resources; the shell is
                // created by the entry point. Browser hosts the very same
                // MainView the desktop window wraps. Posted because the
                // lifetime is attached after the setup callbacks run.
                Dispatcher.UIThread.Post(() =>
                {
                    if (Application.Current?.ApplicationLifetime is not ISingleViewApplicationLifetime singleView)
                        return;
                    singleView.MainView = new MainView
                    {
                        // Browser file picking/saving is not wired yet: the
                        // pickers need the JS storage bridge (see the spike
                        // notes), so the editor stays in its first-run state.
                        DataContext = new MainViewModel(
                            () => Task.FromResult<string?>(null),
                            () => Task.FromResult<string?>(null)),
                    };
                });
            })
            .LogToTrace();
}
