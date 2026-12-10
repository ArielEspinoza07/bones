using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <param name="TestsProjectFile">The created test project, or <c>null</c> when it was created without tests.</param>
public sealed record AddProjectResult(string ProjectFile, string? TestsProjectFile);

/// <summary>
/// Creates a production project in src/ and, unless told otherwise, its test project in tests/.
/// Either both are created and added to the solution, or nothing is left behind.
/// </summary>
public sealed class AddProject(RepositoryLayout layout, RepositoryState state, IDotnetCli dotnet, AddTests addTests)
{
    public async Task<AddProjectResult> ExecuteAsync(ProjectName name, bool withTests, CancellationToken ct)
    {
        var solutionFile = state.FindSolutionFile();

        // Validate everything up front so a failure is reported before anything is created.
        state.RequireBuildProps();

        var projectDir = layout.SrcDir(name);
        if (Directory.Exists(projectDir))
            throw new BonesException($"Project '{name}' already exists at '{projectDir}'.");

        if (withTests)
        {
            state.RequireTestsBuildProps();

            if (Directory.Exists(layout.TestsDir(name)))
                throw new BonesException(
                    $"Test project '{name.TestsName}' already exists at '{layout.TestsDir(name)}'.");
        }

        var projectFile = layout.SrcProjectFile(name);
        var addedToSolution = false;

        Directory.CreateDirectory(projectDir);
        try
        {
            await File.WriteAllTextAsync(projectFile, Templates.ProductionProject, ct);
            await dotnet.AddToSolutionAsync(solutionFile, projectFile, "src", ct);
            addedToSolution = true;

            var testsProjectFile = withTests ? await addTests.ExecuteAsync(name, ct) : null;

            return new AddProjectResult(projectFile, testsProjectFile);
        }
        catch (Exception failure)
        {
            // AddTests cleans up after itself; undo what this use case did. Not cancellable:
            // a Ctrl+C must still leave a consistent repository.
            try
            {
                if (addedToSolution)
                    await dotnet.RemoveFromSolutionAsync(solutionFile, projectFile, CancellationToken.None);
            }
            catch (BonesException cleanupFailure)
            {
                throw new BonesException(
                    $"{failure.Message}{Environment.NewLine}"
                    + $"Cleanup also failed: remove '{projectFile}' from '{solutionFile}' manually. {cleanupFailure.Message}");
            }
            finally
            {
                Directory.Delete(projectDir, recursive: true);
            }

            throw;
        }
    }
}
