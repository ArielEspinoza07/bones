using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <param name="TestsProjectFile">The created test project, or <c>null</c> when it was created without tests.</param>
public sealed record AddProjectResult(string ProjectFile, string? TestsProjectFile);

/// <summary>
/// Creates a production project in src/ and, unless told otherwise, its test project in tests/.
/// </summary>
public sealed class AddProject(RepositoryLayout layout, RepositoryState state, IDotnetCli dotnet, AddTests addTests)
{
    public async Task<AddProjectResult> ExecuteAsync(ProjectName name, bool withTests, CancellationToken ct)
    {
        var solutionFile = state.FindSolutionFile();

        // Validate everything up front so a failure never leaves half a project behind.
        var projectDir = layout.SrcDir(name);
        if (Directory.Exists(projectDir))
            throw new BonesException($"Project '{name}' already exists at '{projectDir}'.");

        if (withTests && Directory.Exists(layout.TestsDir(name)))
            throw new BonesException($"Test project '{name.TestsName}' already exists at '{layout.TestsDir(name)}'.");

        var projectFile = layout.SrcProjectFile(name);

        Directory.CreateDirectory(projectDir);
        await File.WriteAllTextAsync(projectFile, Templates.ProductionProject, ct);
        await dotnet.AddToSolutionAsync(solutionFile, projectFile, "src", ct);

        var testsProjectFile = withTests ? await addTests.ExecuteAsync(name, ct) : null;

        return new AddProjectResult(projectFile, testsProjectFile);
    }
}
