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
    public string TestsBuildPropsFile => Path.Combine(TestsRoot, "Directory.Build.props");

    public RepositoryLayout(string root)
    {
        if (!Path.IsPathFullyQualified(root))
            throw new ArgumentException($"Repository root must be an absolute path, got '{root}'.", nameof(root));

        Root = Path.GetFullPath(root);
    }

    public string SrcDir(ProjectName name) => Path.Combine(SrcRoot, name.Value);
    public string SrcProjectFile(ProjectName name) => Path.Combine(SrcDir(name), $"{name.Value}.csproj");

    public string TestsDir(ProjectName name) => Path.Combine(TestsRoot, name.TestsName);
    public string TestsProjectFile(ProjectName name) => Path.Combine(TestsDir(name), $"{name.TestsName}.csproj");
}
