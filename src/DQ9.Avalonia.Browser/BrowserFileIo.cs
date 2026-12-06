using System;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using System.Threading.Tasks;

namespace DQ9.Avalonia.Web;

/// <summary>
/// JS interop bridge for save-file I/O in the browser. The module is imported
/// once at startup; every subsequent call is synchronous apart from the file
/// picker itself.
/// </summary>
internal static partial class BrowserFileIo
{
    private const string Module = "dq9-io.js";

    private static Task? _module;

    /// <summary>Imports the JS module. Safe to call more than once.</summary>
    // JSHost.ImportAsync resolves relative URLs against _framework/, so "../"
    // reaches the site root. That keeps the module reachable both at the site
    // root and under the GitHub Pages sub-path (/DQIX-Save-Linux/), where a
    // root-absolute "/dq9-io.js" would 404.
    internal static Task EnsureLoadedAsync() => _module ??= JSHost.ImportAsync(Module, "../dq9-io.js");

    [JSImport("pickSaveFile", Module)]
    private static partial Task<string?> PickSaveFileCore();

    [JSImport("downloadSaveFile", Module)]
    private static partial void DownloadSaveFileCore(string fileName, string base64);

    /// <summary>
    /// Runs the browser file picker and returns the file name with its bytes,
    /// or null when the user cancels. The payload is JSON with base64 data so
    /// no typed-array marshalling is needed.
    /// </summary>
    internal static async Task<(string Name, byte[] Data)?> PickAsync()
    {
        await EnsureLoadedAsync();
        var json = await PickSaveFileCore();
        if (string.IsNullOrEmpty(json))
            return null;

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (!root.TryGetProperty("name", out var name) ||
            !root.TryGetProperty("base64", out var base64))
        {
            return null;
        }

        var fileName = name.GetString();
        var payload = base64.GetString();
        if (string.IsNullOrEmpty(fileName) || payload == null)
            return null;

        return (fileName, Convert.FromBase64String(payload));
    }

    /// <summary>Hands the bytes to the browser as a download.</summary>
    internal static void Download(string fileName, byte[] data)
        => DownloadSaveFileCore(fileName, Convert.ToBase64String(data));
}
