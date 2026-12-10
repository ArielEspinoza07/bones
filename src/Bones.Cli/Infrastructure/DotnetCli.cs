using System.Text.Json;

using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Infrastructure;

/// <summary>
/// Runs the dotnet executable from the repository root, so global.json selects the SDK.
/// Output is captured and only surfaced when a command fails.
/// </summary>
public sealed class DotnetCli(ProcessRunner runner, RepositoryLayout layout) : IDotnetCli
{
    private static readonly Dictionary<string, string> Environment = new() { ["DOTNET_NOLOGO"] = "1" };

    public async Task<SdkVersion> GetSdkVersionAsync(CancellationToken ct) =>
        SdkVersion.Parse(await RunAsync(ct, "--version"));

    public async Task<string> GetLatestPackageVersionAsync(PackageId package, CancellationToken ct)
    {
        // Without --prerelease the search only returns stable versions, grouped by NuGet source.
        var json = await RunAsync(ct, "package", "search", package.Value, "--exact-match", "--format", "json");

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var latest = root.GetProperty("searchResult").EnumerateArray()
            .SelectMany(source => source.GetProperty("packages").EnumerateArray())
            .Select(entry => entry.GetProperty("version").GetString())
            .Select(raw => (Raw: raw, Parsed: ParseStableVersion(raw)))
            .Where(version => version.Parsed is not null)
            .OrderByDescending(version => version.Parsed)
            .Select(version => version.Raw)
            .FirstOrDefault();

        if (latest is null)
            throw new BonesException(
                $"No stable version of '{package}' found in the configured NuGet sources."
                + (root.GetProperty("problems").GetArrayLength() > 0
                    ? $" Problems reported: {root.GetProperty("problems").GetRawText()}"
                    : ""));

        return latest;
    }

    public Task NewSolutionAsync(SolutionName name, CancellationToken ct) =>
        RunAsync(ct, "new", "sln", "--name", name.Value, "--format", "slnx", "--output", layout.Root);

    public Task NewGitignoreAsync(CancellationToken ct) =>
        RunAsync(ct, "new", "gitignore", "--output", layout.Root, "--force");

    public Task NewEditorConfigAsync(CancellationToken ct) =>
        RunAsync(ct, "new", "editorconfig", "--output", layout.Root, "--force");

    public Task AddToSolutionAsync(string solutionFile, string projectFile, string solutionFolder, CancellationToken ct) =>
        RunAsync(ct, "sln", solutionFile, "add", projectFile, "--solution-folder", solutionFolder);

    public Task RemoveFromSolutionAsync(string solutionFile, string projectFile, CancellationToken ct) =>
        RunAsync(ct, "sln", solutionFile, "remove", projectFile);

    public Task AddProjectReferenceAsync(string fromProjectFile, string toProjectFile, CancellationToken ct) =>
        RunAsync(ct, "add", fromProjectFile, "reference", toProjectFile);

    public Task AddPackageAsync(string projectFile, PackageId package, string? version, CancellationToken ct) =>
        version is null
            ? RunAsync(ct, "add", projectFile, "package", package.Value)
            : RunAsync(ct, "add", projectFile, "package", package.Value, "--version", version);

    private Task<string> RunAsync(CancellationToken ct, params string[] arguments) =>
        runner.RunAsync("dotnet", layout.Root, arguments, Environment, ct);

    private static Version? ParseStableVersion(string? raw)
    {
        if (raw is null || raw.Contains('-'))
            return null;

        var withoutMetadata = raw.Split('+')[0];
        return Version.TryParse(withoutMetadata, out var version) ? version : null;
    }
}
