using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Support;

public sealed record GotSdkVersion;
public sealed record CreatedSolution(SolutionName Name);
public sealed record CreatedGitignore;
public sealed record CreatedEditorConfig;
public sealed record AddedToSolution(string SolutionFile, string ProjectFile, string SolutionFolder);
public sealed record AddedProjectReference(string FromProjectFile, string ToProjectFile);
public sealed record AddedPackage(string ProjectFile, PackageId Package, string? Version);

/// <summary>Records every SDK operation in order without running anything.</summary>
public sealed class FakeDotnetCli : IDotnetCli
{
    public const string SdkVersion = "10.0.404";

    private readonly List<object> _calls = [];

    public IReadOnlyList<object> Calls => _calls;

    public Task<string> GetSdkVersionAsync(CancellationToken ct) => Record(new GotSdkVersion(), SdkVersion);

    public Task NewSolutionAsync(SolutionName name, CancellationToken ct) => Record(new CreatedSolution(name));

    public Task NewGitignoreAsync(CancellationToken ct) => Record(new CreatedGitignore());

    public Task NewEditorConfigAsync(CancellationToken ct) => Record(new CreatedEditorConfig());

    public Task AddToSolutionAsync(string solutionFile, string projectFile, string solutionFolder, CancellationToken ct) =>
        Record(new AddedToSolution(solutionFile, projectFile, solutionFolder));

    public Task AddProjectReferenceAsync(string fromProjectFile, string toProjectFile, CancellationToken ct) =>
        Record(new AddedProjectReference(fromProjectFile, toProjectFile));

    public Task AddPackageAsync(string projectFile, PackageId package, string? version, CancellationToken ct) =>
        Record(new AddedPackage(projectFile, package, version));

    private Task Record(object call)
    {
        _calls.Add(call);
        return Task.CompletedTask;
    }

    private Task<T> Record<T>(object call, T result)
    {
        _calls.Add(call);
        return Task.FromResult(result);
    }
}
