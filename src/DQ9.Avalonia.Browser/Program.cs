using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DQ9.Avalonia;
using DQ9.Avalonia.ViewModels;
using DQ9.Avalonia.Views;
using DQ9.Avalonia.Web;

internal static class Program
{
    // Boots the shared Avalonia application inside the browser runtime.
    // The desktop entry point (Program.cs of DQ9.Avalonia) is not compiled
    // into this head: browser-wasm has no classic desktop lifetime, and
    // Avalonia.Browser refuses Window instances altogether.
    private static async Task Main(string[] args)
    {
        // Import the file I/O module before the UI can call into it; save
        // writes are synchronous JS calls and must not race the import.
        await BrowserFileIo.EnsureLoadedAsync();
        await BuildAvaloniaApp().StartBrowserAppAsync("out");
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .WithInterFont()
            .AfterSetup(_ =>
            {
                // App.axaml.cs only loads styles/resources; the shell is
                // created by the entry point. Browser hosts the very same
                // MainView the desktop window wraps. Posted because the
                // lifetime is attached after the setup callbacks run.
                Dispatcher.UIThread.Post(HostMainView);
            })
            .LogToTrace();

    private static void HostMainView()
    {
        if (Application.Current?.ApplicationLifetime is not ISingleViewApplicationLifetime singleView)
            return;

        singleView.MainView = new MainView { DataContext = CreateViewModel() };
    }

    private static MainViewModel CreateViewModel()
    {
        var store = new BrowserSaveFileStore();
        string? openDocument = null;

        // Open: the picker returns the file name plus its bytes, which the
        // store keeps for the session.
        async Task<string?> PickOpenAsync()
        {
            var picked = await BrowserFileIo.PickAsync();
            if (picked is not { } file)
                return null;
            store.Put(file.Name, file.Data);
            openDocument = file.Name;
            return file.Name;
        }

        // Save as: a page has no writable file handle, so the current name is
        // reused and the store turns the write into a download.
        Task<string?> PickSaveAsAsync()
            => Task.FromResult<string?>(openDocument ?? "dq9-save-editor.sav");

        return new MainViewModel(PickOpenAsync, PickSaveAsAsync, store: store);
    }
}
