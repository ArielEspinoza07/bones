namespace Bones.Cli.Domain;

/// <summary>
/// Directory and file conventions of a bones repository. Computes paths only; it never touches the disk.
/// </summary>
public sealed class RepositoryLayout
{
    public string Root { get; }

    public string SrcRoot => Path.Combine(Root, "src");
    public string TestsRoot => Path.Combine(Root, "tests");

    public string BuildPropsFile => Path.Combine(Root, "Directory.Build.props");
    public string PackagesPropsFile => Path.Combine(Root, "Directory.Packages.props");
    public string SrcBuildPropsFile => Path.Combine(SrcRoot, "Directory.Build.props");
    public string TestsBuildPropsFile => Path.Combine(TestsRoot, "Directory.Build.props");
    public string GlobalJsonFile => Path.Combine(Root, "global.json");
    public string GitignoreFile => Path.Combine(Root, ".gitignore");
    public string EditorConfigFile => Path.Combine(Root, ".editorconfig");
    public string GitAttributesFile => Path.Combine(Root, ".gitattributes");
    public string LicenseFile => Path.Combine(Root, "LICENSE");
    public string ReadmeFile => Path.Combine(Root, "README.md");

    public string WorkflowsDir => Path.Combine(Root, ".github", "workflows");
    public string CiWorkflowFile => Path.Combine(WorkflowsDir, "ci.yml");
    public string PublishWorkflowFile => Path.Combine(WorkflowsDir, "publish.yml");
    public string DependabotFile => Path.Combine(Root, ".github", "dependabot.yml");

    public RepositoryLayout(string root)
    {
        if (!Path.IsPathFullyQualified(root))
            throw new ArgumentException($"Repository root must be an absolute path, got '{root}'.", nameof(root));

        Root = Path.GetFullPath(root);
    }

    public string SolutionFile(SolutionName name) => Path.Combine(Root, $"{name.Value}.slnx");

    public string SrcDir(ProjectName name) => Path.Combine(SrcRoot, name.Value);
    public string SrcProjectFile(ProjectName name) => Path.Combine(SrcDir(name), $"{name.Value}.csproj");

    public string TestsDir(ProjectName name) => Path.Combine(TestsRoot, name.TestsName);
    public string TestsProjectFile(ProjectName name) => Path.Combine(TestsDir(name), $"{name.TestsName}.csproj");

    public string ProjectFile(ProjectTarget target) =>
        target.IsTests ? TestsProjectFile(target.Project) : SrcProjectFile(target.Project);
}
