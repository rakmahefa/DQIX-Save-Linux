using System;
using System.IO;
using DQ9_Cheat.Services;
using Xunit;

namespace DQ9.Core.Tests;

/// <summary>
/// P2 tests for the portable path service: XDG variables honoured when set,
/// documented fallbacks otherwise. On Unix the fallback root is the profile,
/// which HOME points at a temporary directory here; Windows reads the profile
/// from the OS (HOME is ignored), so the expected root is computed per
/// platform instead of assuming the override applies everywhere.
/// </summary>
[Collection(EnvironmentCollection.Name)]
public class XdgPathsTests : IDisposable
{
    private readonly string _home;

    public XdgPathsTests()
    {
        _home = Path.Combine(Path.GetTempPath(), "dq9-xdg-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_home);
        Environment.SetEnvironmentVariable("HOME", _home);
    }

    /// <summary>
    /// Root the service falls back to when no XDG variable is set: the user
    /// profile, with the AppData\Local layer Windows adds. On Unix this is the
    /// HOME override set by the constructor; on Windows it is the real profile.
    /// </summary>
    private static string FallbackRoot
    {
        get
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return OperatingSystem.IsWindows()
                ? Path.Combine(profile, "AppData", "Local")
                : profile;
        }
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", null);
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", null);
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", null);
        Directory.Delete(_home, true);
    }

    [Fact]
    public void UnsetVariables_FallBackToHomeDirectories()
    {
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", null);
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", null);
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", null);
        Assert.Equal(Path.Combine(FallbackRoot, ".config"), XdgPaths.ConfigHome);
        Assert.Equal(Path.Combine(FallbackRoot, ".local", "share"), XdgPaths.DataHome);
        Assert.Equal(Path.Combine(FallbackRoot, ".cache"), XdgPaths.CacheHome);
    }

    [Fact]
    public void EmptyVariables_FallBackLikeUnset()
    {
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", "");
        Assert.Equal(Path.Combine(FallbackRoot, ".cache"), XdgPaths.CacheHome);
    }

    [Fact]
    public void SetVariables_AreHonouredVerbatim()
    {
        var custom = Path.Combine(_home, "custom-cache");
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", custom);
        Assert.Equal(custom, XdgPaths.CacheHome);
        Assert.Equal(Path.Combine(custom, XdgPaths.AppFolder), XdgPaths.CacheDirectory());
    }

    [Fact]
    public void RelativeVariables_AreIgnored()
    {
        // The XDG spec requires an absolute path; a relative value must be
        // treated as unset.
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", "relative/cache");
        Assert.Equal(Path.Combine(FallbackRoot, ".cache"), XdgPaths.CacheHome);
    }

    [Fact]
    public void GetCacheFilePath_LandsUnderTheCacheDirectory()
    {
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", null);
        var path = XdgPaths.GetCacheFilePath("MapSearch.dat");
        Assert.Equal(Path.Combine(FallbackRoot, ".cache", XdgPaths.AppFolder, "MapSearch.dat"), path);
    }

    [Fact]
    public void EnsureDirectory_CreatesMissingFolders()
    {
        var directory = Path.Combine(_home, "nested", "dir");
        Assert.Equal(directory, XdgPaths.EnsureDirectory(directory));
        Assert.True(Directory.Exists(directory));
    }
}
