using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class AddProjectTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly ProjectName _billing = ProjectName.Parse("Acme.Billing");

    private AddProject Sut => new(
        _repo.Layout, _repo.State, _dotnet, new AddTests(_repo.Layout, _repo.State, _dotnet));

    [Fact]
    public async Task Creates_the_production_and_test_projects_and_adds_both_to_the_solution()
    {
        var solution = _repo.WithSolution();

        var result = await Sut.ExecuteAsync(_billing, withTests: true, Ct);

        var layout = _repo.Layout;
        Assert.Equal(layout.SrcProjectFile(_billing), result.ProjectFile);
        Assert.Equal(layout.TestsProjectFile(_billing), result.TestsProjectFile);
        Assert.True(File.Exists(result.ProjectFile));
        Assert.True(File.Exists(result.TestsProjectFile));
        Assert.Equal(
            [
                new AddedToSolution(solution, result.ProjectFile, "src"),
                new AddedToSolution(solution, result.TestsProjectFile, "tests"),
            ],
            _dotnet.Calls);
    }

    [Fact]
    public async Task Writes_project_files_without_package_versions()
    {
        _repo.WithSolution();

        var result = await Sut.ExecuteAsync(_billing, withTests: true, Ct);

        Assert.DoesNotContain("Version", File.ReadAllText(result.ProjectFile));
        Assert.DoesNotContain("Version", File.ReadAllText(result.TestsProjectFile!));
    }

    [Fact]
    public async Task Creates_only_the_production_project_without_tests()
    {
        var solution = _repo.WithSolution();

        var result = await Sut.ExecuteAsync(_billing, withTests: false, Ct);

        Assert.Null(result.TestsProjectFile);
        Assert.False(Directory.Exists(_repo.Layout.TestsDir(_billing)));
        Assert.Equal([new AddedToSolution(solution, result.ProjectFile, "src")], _dotnet.Calls);
    }

    [Fact]
    public async Task Rejects_an_existing_project_without_changing_anything()
    {
        _repo.WithSolution();
        var existing = _repo.WithProductionProject("Acme.Billing");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        Assert.Contains("already exists", ex.Message);
        Assert.Equal("<Project />", File.ReadAllText(existing));
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Rejects_an_existing_test_project_before_creating_the_production_project()
    {
        _repo.WithSolution();
        _repo.WithTestsProject("Acme.Billing");

        await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Requires_an_initialized_repository()
    {
        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        Assert.Contains("Run 'bones init' first", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
    }

    public void Dispose() => _repo.Dispose();
}
