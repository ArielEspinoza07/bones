using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Support;

/// <summary>Reports fixed, recognizable major versions; unknown actions fail like an unreachable repository.</summary>
public sealed class FakeGitHubActions : IGitHubActions
{
    public Dictionary<string, string> MajorVersions { get; } = new()
    {
        ["actions/checkout"] = "v91",
        ["actions/setup-dotnet"] = "v92",
        ["NuGet/login"] = "v93",
        ["softprops/action-gh-release"] = "v94",
    };

    public Task<string> GetLatestMajorVersionAsync(string action, CancellationToken ct) =>
        MajorVersions.TryGetValue(action, out var version)
            ? Task.FromResult(version)
            : Task.FromException<string>(new BonesException($"GitHub action '{action}' could not be resolved."));
}
