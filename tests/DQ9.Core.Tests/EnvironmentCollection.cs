using Xunit;

namespace DQ9.Core.Tests;

/// <summary>
/// Tests that write process-wide environment variables (XDG_*, HOME) share this
/// collection so they never overlap: xUnit gives each test class its own
/// collection, and a class reading XDG_* while another rewrites it would be
/// reading a value the test never set.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentCollection
{
    public const string Name = "Process environment";
}
