using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <summary>
/// Adds a NuGet package to a production or test project. With central package management
/// the SDK records the version in Directory.Packages.props.
/// </summary>
public sealed class AddPackage(RepositoryState state, IDotnetCli dotnet)
{
    /// <param name="version">Exact version, or <c>null</c> for the latest stable one.</param>
    public async Task ExecuteAsync(PackageId package, string? version, ProjectTarget target, CancellationToken ct)
    {
        var projectFile = state.RequireProjectFile(target);

        await dotnet.AddPackageAsync(projectFile, package, version, ct);
    }
}
