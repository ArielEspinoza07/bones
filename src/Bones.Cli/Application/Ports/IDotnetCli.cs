using Bones.Cli.Domain;

namespace Bones.Cli.Application.Ports;

/// <summary>
/// Operations bones delegates to the .NET SDK. Commands run from the repository root.
/// </summary>
/// <remarks>Implementations throw <see cref="BonesException"/> when the SDK reports a failure.</remarks>
public interface IDotnetCli
{
    Task<SdkVersion> GetSdkVersionAsync(CancellationToken ct);

    /// <summary>Latest stable version of a package across the configured NuGet sources.</summary>
    /// <exception cref="BonesException">No stable version was found.</exception>
    Task<string> GetLatestPackageVersionAsync(PackageId package, CancellationToken ct);

    Task NewSolutionAsync(SolutionName name, CancellationToken ct);

    /// <summary>Writes the SDK's .gitignore template to the repository root, replacing any existing file.</summary>
    Task NewGitignoreAsync(CancellationToken ct);

    /// <summary>Writes the SDK's .editorconfig template to the repository root, replacing any existing file.</summary>
    Task NewEditorConfigAsync(CancellationToken ct);

    Task AddToSolutionAsync(string solutionFile, string projectFile, string solutionFolder, CancellationToken ct);

    Task RemoveFromSolutionAsync(string solutionFile, string projectFile, CancellationToken ct);

    Task AddProjectReferenceAsync(string fromProjectFile, string toProjectFile, CancellationToken ct);

    /// <param name="version">Exact version, or <c>null</c> to let NuGet resolve the latest stable one.</param>
    Task AddPackageAsync(string projectFile, PackageId package, string? version, CancellationToken ct);
}
