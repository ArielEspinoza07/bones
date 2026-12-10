using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

public sealed record InitRepositoryResult(
    string SolutionFile,
    IReadOnlyList<string> WrittenFiles,
    IReadOnlyList<string> SkippedFiles);

/// <summary>
/// Creates the root structure of a new repository: src/, tests/, shared build files and the solution.
/// Existing scaffold files are kept unless <c>overwrite</c> is set; an existing solution always aborts.
/// </summary>
public sealed class InitRepository(RepositoryLayout layout, RepositoryState state, IDotnetCli dotnet)
{
    public async Task<InitRepositoryResult> ExecuteAsync(SolutionName name, bool overwrite, CancellationToken ct)
    {
        if (state.HasSolution())
            throw new BonesException(
                $"'{layout.Root}' already contains a solution; 'bones init' only runs on a new repository.");

        var written = new List<string>();
        var skipped = new List<string>();

        async Task Generate(string path, Func<CancellationToken, Task> generate)
        {
            if (File.Exists(path) && !overwrite)
            {
                skipped.Add(path);
                return;
            }

            await generate(ct);
            written.Add(path);
        }

        Task Write(string path, string content) =>
            Generate(path, token => File.WriteAllTextAsync(path, content, token));

        var sdkVersion = await dotnet.GetSdkVersionAsync(ct);

        Directory.CreateDirectory(layout.SrcRoot);
        Directory.CreateDirectory(layout.TestsRoot);

        await Write(layout.GlobalJsonFile, Templates.GlobalJson(sdkVersion));
        await Write(layout.BuildPropsFile, Templates.BuildProps);
        await Write(layout.PackagesPropsFile, Templates.PackagesProps);
        await Write(layout.TestsBuildPropsFile, Templates.TestsBuildProps);
        await Write(layout.ReadmeFile, Templates.Readme(name.Value));
        await Generate(layout.GitignoreFile, dotnet.NewGitignoreAsync);
        await Generate(layout.EditorConfigFile, dotnet.NewEditorConfigAsync);

        await dotnet.NewSolutionAsync(name, ct);

        return new InitRepositoryResult(layout.SolutionFile(name), written, skipped);
    }
}
