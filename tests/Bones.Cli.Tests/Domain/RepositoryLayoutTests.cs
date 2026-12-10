using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Domain;

public class RepositoryLayoutTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "repo");

    private readonly RepositoryLayout _layout = new(Root);
    private readonly ProjectName _billing = ProjectName.Parse("Acme.Billing");

    [Fact]
    public void Places_production_projects_under_src()
    {
        Assert.Equal(Path.Combine(Root, "src", "Acme.Billing"), _layout.SrcDir(_billing));
        Assert.Equal(
            Path.Combine(Root, "src", "Acme.Billing", "Acme.Billing.csproj"),
            _layout.SrcProjectFile(_billing));
    }

    [Fact]
    public void Places_test_projects_under_tests_with_the_tests_suffix()
    {
        Assert.Equal(Path.Combine(Root, "tests", "Acme.Billing.Tests"), _layout.TestsDir(_billing));
        Assert.Equal(
            Path.Combine(Root, "tests", "Acme.Billing.Tests", "Acme.Billing.Tests.csproj"),
            _layout.TestsProjectFile(_billing));
    }

    [Fact]
    public void Resolves_the_project_file_of_a_target()
    {
        Assert.Equal(_layout.SrcProjectFile(_billing), _layout.ProjectFile(ProjectTarget.Production(_billing)));
        Assert.Equal(_layout.TestsProjectFile(_billing), _layout.ProjectFile(ProjectTarget.Tests(_billing)));
    }

    [Fact]
    public void Places_the_solution_at_the_root_as_slnx()
    {
        Assert.Equal(Path.Combine(Root, "Acme.slnx"), _layout.SolutionFile(SolutionName.Parse("Acme")));
    }

    [Fact]
    public void Places_shared_build_files_at_the_root_and_test_props_under_tests()
    {
        Assert.Equal(Path.Combine(Root, "Directory.Build.props"), _layout.BuildPropsFile);
        Assert.Equal(Path.Combine(Root, "Directory.Packages.props"), _layout.PackagesPropsFile);
        Assert.Equal(Path.Combine(Root, "global.json"), _layout.GlobalJsonFile);
        Assert.Equal(Path.Combine(Root, "tests", "Directory.Build.props"), _layout.TestsBuildPropsFile);
    }

    [Fact]
    public void Normalizes_the_root_path()
    {
        var layout = new RepositoryLayout(Path.Combine(Root, "nested", ".."));

        Assert.Equal(Root, layout.Root);
    }

    [Theory]
    [InlineData("repo")]
    [InlineData("./repo")]
    [InlineData("")]
    public void Rejects_a_relative_root(string root)
    {
        Assert.Throws<ArgumentException>(() => new RepositoryLayout(root));
    }
}
