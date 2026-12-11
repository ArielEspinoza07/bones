using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <param name="Overwrite">Replace scaffold files that already exist, such as README.md or .gitignore.</param>
/// <param name="Author">The package author; <c>null</c> takes git's <c>user.name</c>.</param>
/// <param name="License">The license of the packages.</param>
public sealed record InitOptions(bool Overwrite = false, string? Author = null, PackageLicense License = PackageLicense.Mit);

/// <param name="Author">The package author written to src/Directory.Build.props, or <c>null</c> when none was found.</param>
/// <param name="CreatedGitRepository">Whether a git repository was created; an existing one is kept.</param>
public sealed record InitRepositoryResult(
    string SolutionFile,
    IReadOnlyList<string> WrittenFiles,
    IReadOnlyList<string> SkippedFiles,
    string? Author,
    bool CreatedGitRepository);

/// <summary>
/// Creates the root structure of a new repository: src/, tests/, shared build files, GitHub workflows, the solution
/// and, unless it is already one, a git repository. Existing scaffold files are kept unless
/// <see cref="InitOptions.Overwrite"/> is set; an existing solution always aborts.
/// </summary>
public sealed class InitRepository(
    RepositoryLayout layout,
    RepositoryState state,
    IDotnetCli dotnet,
    IGitHubActions gitHubActions,
    IGit git,
    TimeProvider time)
{
    public async Task<InitRepositoryResult> ExecuteAsync(SolutionName name, InitOptions options, CancellationToken ct)
    {
        if (state.HasSolution())
            throw new BonesException(
                $"'{layout.Root}' already contains a solution; 'bones init' only runs on a new repository.");

        var written = new List<string>();
        var skipped = new List<string>();

        async Task Generate(string path, Func<CancellationToken, Task> generate)
        {
            if (File.Exists(path) && !options.Overwrite)
            {
                skipped.Add(path);
                return;
            }

            await generate(ct);
            written.Add(path);
        }

        Task Write(string path, string content) =>
            Generate(path, token => File.WriteAllTextAsync(path, content, token));

        // Resolve everything that needs the SDK, NuGet, GitHub or git before touching the disk.
        var sdk = await dotnet.GetSdkVersionAsync(ct);
        var testPackages = await Task.WhenAll(Templates.TestPackages.Select(async id =>
            (id, await dotnet.GetLatestPackageVersionAsync(id, ct))));
        var actionVersions = (await Task.WhenAll(Templates.WorkflowActions.Select(async action =>
                KeyValuePair.Create(action, await gitHubActions.GetLatestMajorVersionAsync(action, ct)))))
            .ToDictionary();
        var isGitRepository = await git.IsRepositoryAsync(ct);
        var author = string.IsNullOrWhiteSpace(options.Author)
            ? await git.GetUserNameAsync(ct)
            : options.Author.Trim();

        Directory.CreateDirectory(layout.SrcRoot);
        Directory.CreateDirectory(layout.TestsRoot);
        Directory.CreateDirectory(layout.WorkflowsDir);

        await Write(layout.GlobalJsonFile, Templates.GlobalJson(sdk));
        await Write(layout.BuildPropsFile, Templates.BuildProps(sdk));
        await Write(layout.SrcBuildPropsFile, Templates.SrcBuildProps(author, options.License));
        await Write(layout.PackagesPropsFile, Templates.PackagesProps(testPackages));
        await Write(layout.TestsBuildPropsFile, Templates.TestsBuildProps(Templates.TestPackages));
        await Write(layout.ReadmeFile, Templates.Readme(name.Value));
        if (options.License == PackageLicense.Mit)
        {
            // MIT needs a copyright holder: without an author, the contributors of the project.
            var holder = author ?? $"The {name.Value} contributors";
            await Write(layout.LicenseFile, Templates.MitLicense(time.GetUtcNow().Year, holder));
        }

        await Write(layout.CiWorkflowFile, Templates.CiWorkflow(actionVersions));
        await Write(layout.PublishWorkflowFile, Templates.PublishWorkflow(actionVersions));
        await Write(layout.DependabotFile, Templates.Dependabot);
        await Write(layout.GitAttributesFile, Templates.GitAttributes);
        await Generate(layout.GitignoreFile, dotnet.NewGitignoreAsync);
        await Generate(layout.EditorConfigFile, async token =>
        {
            await dotnet.NewEditorConfigAsync(token);
            await File.AppendAllTextAsync(layout.EditorConfigFile, Templates.EditorConfigTestRules, token);
        });

        await dotnet.NewSolutionAsync(name, ct);

        if (!isGitRepository)
            await git.InitAsync(ct);

        return new InitRepositoryResult(layout.SolutionFile(name), written, skipped, author, !isGitRepository);
    }
}
