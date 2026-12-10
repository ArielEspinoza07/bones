using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <summary>
/// Creates tests/X.Tests for an existing production project src/X and adds it to the solution.
/// If adding it to the solution fails, the created directory is removed.
/// </summary>
public sealed class AddTests(RepositoryLayout layout, RepositoryState state, IDotnetCli dotnet)
{
    /// <returns>Path of the created test project file.</returns>
    public async Task<string> ExecuteAsync(ProjectName name, CancellationToken ct)
    {
        var solutionFile = state.FindSolutionFile();
        var productionProjectFile = state.RequireProjectFile(ProjectTarget.Production(name));
        state.RequireTestsBuildProps();

        var testsDir = layout.TestsDir(name);
        if (Directory.Exists(testsDir))
            throw new BonesException($"Test project '{name.TestsName}' already exists at '{testsDir}'.");

        var testsProjectFile = layout.TestsProjectFile(name);
        var reference = Path.GetRelativePath(testsDir, productionProjectFile);

        Directory.CreateDirectory(testsDir);
        try
        {
            await File.WriteAllTextAsync(testsProjectFile, Templates.TestProject(reference), ct);
            await dotnet.AddToSolutionAsync(solutionFile, testsProjectFile, "tests", ct);
        }
        catch
        {
            Directory.Delete(testsDir, recursive: true);
            throw;
        }

        return testsProjectFile;
    }
}
