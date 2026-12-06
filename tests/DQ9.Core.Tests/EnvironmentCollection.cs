using Xunit;

namespace DQ9.Core.Tests;

/// <summary>
/// Tests that write process-wide environment variables (XDG_*, HOME) share
/// this collection so they never overlap. xUnit runs each test class in its
/// own collection, and parallel classes made XdgPathsTests read an XDG_CACHE_HOME
/// value that ValidationTests had just set — a race that only showed up on the
/// slower Windows runner.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentCollection
{
    public const string Name = "Process environment";
}
