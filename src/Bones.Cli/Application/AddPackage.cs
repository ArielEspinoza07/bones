using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <param name="Version">Version the project now uses, or <c>null</c> when it cannot be determined.</param>
/// <param name="PreviousCentralVersion">
/// The version pinned in Directory.Packages.props before a forced change, or <c>null</c> when it did not change.
/// </param>
public sealed record AddPackageResult(string ProjectFile, string? Version, string? PreviousCentralVersion);

/// <summary>
/// Adds a NuGet package to a production or test project. With central package management the version lives in
/// Directory.Packages.props and applies to every project, so changing an existing pin requires <c>force</c>.
/// </summary>
public sealed class AddPackage(RepositoryState state, IDotnetCli dotnet)
{
    /// <param name="version">
    /// Exact version, or <c>null</c> for the version already pinned centrally (or the latest stable one).
    /// </param>
    /// <param name="force">Allow changing a version pinned in Directory.Packages.props for every project.</param>
    public async Task<AddPackageResult> ExecuteAsync(
        PackageId package,
        string? version,
        ProjectTarget target,
        bool force,
        CancellationToken ct)
    {
        var projectFile = state.RequireProjectFile(target);
        var central = state.UsesCentralPackageManagement();
        var pinned = state.CentralPackageVersion(package);

        // The SDK silently replaces the central pin, changing the version of every project that uses the package.
        if (version is not null && pinned is not null && !force && !SameVersion(version, pinned))
            throw new BonesException(
                $"{package} is pinned to {pinned} in Directory.Packages.props, which applies to every project that "
                + $"references it. Adding it with --version {version} would change it for all of them. Omit --version "
                + $"to use {pinned}, or pass --force to change the central version.");

        await dotnet.AddPackageAsync(projectFile, package, version, ct);

        var effective = (central
            ? state.CentralPackageVersion(package)
            : RepositoryState.ProjectPackageVersion(projectFile, package)) ?? version;

        var previous = pinned is not null && effective is not null && !SameVersion(pinned, effective) ? pinned : null;

        return new AddPackageResult(projectFile, effective, previous);
    }

    private static bool SameVersion(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
