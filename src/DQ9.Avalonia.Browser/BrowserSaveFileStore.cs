using System;
using System.Collections.Generic;
using System.IO;
using DQ9.Avalonia.Infrastructure;

namespace DQ9.Avalonia.Web;

/// <summary>
/// Browser document store: the picked bytes live in memory under the file
/// name, and every write is also offered to the user as a download, since a
/// page cannot overwrite the file it opened.
/// </summary>
internal sealed class BrowserSaveFileStore : ISaveFileStore
{
    private readonly Dictionary<string, byte[]> _documents = new(StringComparer.Ordinal);

    /// <summary>Registers the bytes returned by the file picker.</summary>
    public void Put(string name, byte[] data) => _documents[name] = data;

    public byte[] Read(string path)
        => _documents.TryGetValue(path, out var data)
            ? data
            : throw new FileNotFoundException($"'{path}' is not open in this browser session.", path);

    public void Write(string path, byte[] data)
    {
        _documents[path] = data;
        BrowserFileIo.Download(path, data);
    }

    public string GetFileName(string path) => path;
}
