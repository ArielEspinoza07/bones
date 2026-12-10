namespace Bones.Cli.Application.Ports;

/// <summary>
/// Looks up the versions of GitHub Actions used by the generated workflows.
/// </summary>
public interface IGitHubActions
{
    /// <summary>Latest major version tag of an action, e.g. "v7" for "actions/checkout".</summary>
    /// <param name="action">Action repository in "owner/name" form.</param>
    /// <exception cref="Bones.Cli.Domain.BonesException">The action has no major version tag or could not be reached.</exception>
    Task<string> GetLatestMajorVersionAsync(string action, CancellationToken ct);
}
