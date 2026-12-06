using System.IO;

namespace DQ9.Avalonia.Infrastructure;

/// <summary>
/// Where an opened save document lives while it is edited. The desktop head
/// uses the file system; the browser head keeps the picked bytes in memory,
/// because a browser page has no path to write back to.
/// </summary>
public interface ISaveFileStore
{
    /// <summary>Reads a whole document. Throws <see cref="IOException"/> when
    /// it cannot be read (the shell turns that into a status-bar error).</summary>
    byte[] Read(string path);

    /// <summary>Writes a whole document.</summary>
    void Write(string path, byte[] data);

    /// <summary>Display name of a document (file name, not its directory).</summary>
    string GetFileName(string path);
}

/// <summary>Default store: plain file-system access, as the desktop head expects.</summary>
public sealed class FileSystemSaveFileStore : ISaveFileStore
{
    public static readonly FileSystemSaveFileStore Instance = new();

    public byte[] Read(string path) => File.ReadAllBytes(path);

    public void Write(string path, byte[] data) => File.WriteAllBytes(path, data);

    public string GetFileName(string path) => Path.GetFileName(path);
}
