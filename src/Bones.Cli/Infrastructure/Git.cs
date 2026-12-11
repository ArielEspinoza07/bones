using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Infrastructure;

/// <summary>Runs the git executable from the repository root.</summary>
public sealed class Git(ProcessRunner runner, RepositoryLayout layout) : IGit
{
    private static readonly Dictionary<string, string> Environment = [];

    public async Task<bool> IsRepositoryAsync(CancellationToken ct) =>
        (await runner.ExecuteAsync("git", layout.Root, ["rev-parse", "--is-inside-work-tree"], Environment, ct))
        is { ExitCode: 0, Output: "true" };

    public Task InitAsync(CancellationToken ct) =>
        runner.RunAsync("git", layout.Root, ["init", "--initial-branch=main"], Environment, ct);

    public async Task<string?> GetUserNameAsync(CancellationToken ct)
    {
        // Exit code 1: the setting is not set.
        var result = await runner.ExecuteAsync("git", layout.Root, ["config", "--get", "user.name"], Environment, ct);

        return result.ExitCode == 0 && result.Output.Length > 0 ? result.Output : null;
    }
}
