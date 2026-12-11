using Bones.Cli.Application;
using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Support;

/// <summary>A throwaway repository root on disk, deleted on dispose.</summary>
public sealed class TempRepository : IDisposable
{
    public RepositoryLayout Layout { get; } = new(Directory.CreateTempSubdirectory("bones-tests-").FullName);

    public RepositoryState State => new(Layout);

    public string Root => Layout.Root;

    public string WithSolution(string name = "Acme")
    {
        var path = Layout.SolutionFile(SolutionName.Parse(name));
        File.WriteAllText(path, "<Solution />");
        return path;
    }

    public string WithProductionProject(string name)
    {
        var projectName = ProjectName.Parse(name);
        Directory.CreateDirectory(Layout.SrcDir(projectName));
        File.WriteAllText(Layout.SrcProjectFile(projectName), "<Project />");
        return Layout.SrcProjectFile(projectName);
    }

    public string WithTestsProject(string name)
    {
        var projectName = ProjectName.Parse(name);
        Directory.CreateDirectory(Layout.TestsDir(projectName));
        File.WriteAllText(Layout.TestsProjectFile(projectName), "<Project />");
        return Layout.TestsProjectFile(projectName);
    }

    /// <summary>The root build settings 'bones init' writes; required before bones creates projects.</summary>
    public string WithBuildProps() => WithFile("Directory.Build.props", "<Project />");

    /// <summary>The shared test settings 'bones init' writes; required before bones creates test projects.</summary>
    public string WithTestsBuildProps() =>
        WithFile(Path.Combine("tests", "Directory.Build.props"), "<Project />");

    public string WithFile(string relativePath, string content)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose()
    {
        // git marks object files read-only, which Directory.Delete refuses to remove on Windows.
        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);

        Directory.Delete(Root, recursive: true);
    }
}
