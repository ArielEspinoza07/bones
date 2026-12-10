using System.Globalization;
using System.Text.RegularExpressions;

using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Infrastructure;

/// <summary>
/// Reads an action's tags with 'git ls-remote'. Actions publish moving major tags (v1, v2, ...),
/// which is what workflows reference; no GitHub API token or rate limit involved.
/// </summary>
public sealed partial class GitHubActions(ProcessRunner runner, RepositoryLayout layout) : IGitHubActions
{
    // Never block on a credential prompt when a repository does not exist.
    private static readonly Dictionary<string, string> Environment = new() { ["GIT_TERMINAL_PROMPT"] = "0" };

    public async Task<string> GetLatestMajorVersionAsync(string action, CancellationToken ct)
    {
        var tags = await runner.RunAsync(
            "git",
            layout.Root,
            ["ls-remote", "--tags", "--refs", $"https://github.com/{action}.git"],
            Environment,
            ct);

        var latest = MajorTag().Matches(tags)
            .Select(match => int.Parse(match.Groups["major"].Value, CultureInfo.InvariantCulture))
            .DefaultIfEmpty(-1)
            .Max();

        return latest >= 0
            ? $"v{latest}"
            : throw new BonesException($"GitHub action '{action}' has no major version tag (v1, v2, ...).");
    }

    [GeneratedRegex(@"refs/tags/v(?<major>\d+)\r?$", RegexOptions.Multiline)]
    private static partial Regex MajorTag();
}
