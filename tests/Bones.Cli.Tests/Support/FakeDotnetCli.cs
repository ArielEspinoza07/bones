using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Support;

public sealed record GotSdkVersion;
public sealed record ResolvedLatestVersion(PackageId Package);
public sealed record CreatedSolution(SolutionName Name);
public sealed record CreatedGitignore;
public sealed record CreatedEditorConfig;
public sealed record AddedToSolution(string SolutionFile, string ProjectFile, string SolutionFolder);
public sealed record RemovedFromSolution(string SolutionFile, string ProjectFile);
public sealed record AddedProjectReference(string FromProjectFile, string ToProjectFile);
public sealed record AddedPackage(string ProjectFile, PackageId Package, string? Version);

/// <summary>Records every SDK operation in order without running anything.</summary>
public sealed class FakeDotnetCli : IDotnetCli
{
    public const string Sdk = "10.0.404";

    /// <summary>The version <see cref="GetSdkVersionAsync"/> reports.</summary>
    public string SdkVersion { get; init; } = Sdk;

    private readonly List<object> _calls = [];

    public IReadOnlyList<object> Calls => _calls;

    /// <summary>Latest version reported per package id; unknown ids fail like an empty NuGet search.</summary>
    public Dictionary<string, string> LatestVersions { get; } = new()
    {
        ["xunit.v3"] = "9.1.0",
        ["Microsoft.Testing.Extensions.CodeCoverage"] = "9.2.0",
    };

    public Task<SdkVersion> GetSdkVersionAsync(CancellationToken ct) =>
        Record(new GotSdkVersion(), Bones.Cli.Domain.SdkVersion.Parse(SdkVersion));

    public Task<string> GetLatestPackageVersionAsync(PackageId package, CancellationToken ct)
    {
        _calls.Add(new ResolvedLatestVersion(package));

        return LatestVersions.TryGetValue(package.Value, out var version)
            ? Task.FromResult(version)
            : Task.FromException<string>(new BonesException($"No stable version of '{package}' found."));
    }

    public Task NewSolutionAsync(SolutionName name, CancellationToken ct) => Record(new CreatedSolution(name));

    public Task NewGitignoreAsync(CancellationToken ct) => Record(new CreatedGitignore());

    public Task NewEditorConfigAsync(CancellationToken ct) => Record(new CreatedEditorConfig());

    public Task AddToSolutionAsync(string solutionFile, string projectFile, string solutionFolder, CancellationToken ct) =>
        Record(new AddedToSolution(solutionFile, projectFile, solutionFolder));

    public Task RemoveFromSolutionAsync(string solutionFile, string projectFile, CancellationToken ct) =>
        Record(new RemovedFromSolution(solutionFile, projectFile));

    public Task AddProjectReferenceAsync(string fromProjectFile, string toProjectFile, CancellationToken ct) =>
        Record(new AddedProjectReference(fromProjectFile, toProjectFile));

    public Task AddPackageAsync(string projectFile, PackageId package, string? version, CancellationToken ct)
    {
        var call = new AddedPackage(projectFile, package, version);
        WhenPackageAdded?.Invoke(call);
        return Record(call);
    }

    /// <summary>Simulates what the SDK writes to disk when a package is added.</summary>
    public Action<AddedPackage>? WhenPackageAdded { get; set; }

    /// <summary>When it matches a call, that call is recorded and then fails like an SDK error.</summary>
    public Func<object, bool> FailWhen { get; set; } = _ => false;

    private Task Record(object call)
    {
        _calls.Add(call);

        return FailWhen(call)
            ? Task.FromException(new BonesException($"Simulated SDK failure on {call}."))
            : Task.CompletedTask;
    }

    private Task<T> Record<T>(object call, T result)
    {
        _calls.Add(call);
        return Task.FromResult(result);
    }
}
