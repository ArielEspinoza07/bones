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

    public AddProjectTests()
    {
        _repo.WithBuildProps();
        _repo.WithTestsBuildProps();
    }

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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Requires_the_root_build_settings_before_creating_anything(bool withTests)
    {
        _repo.WithSolution();
        File.Delete(_repo.Layout.BuildPropsFile);

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests, Ct));

        Assert.Contains("Directory.Build.props' not found", ex.Message);
        Assert.Contains("<TargetFramework>", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Requires_the_shared_test_settings_before_creating_anything()
    {
        _repo.WithSolution();
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        Assert.Contains("Directory.Build.props' not found", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Does_not_need_the_shared_test_settings_without_tests()
    {
        _repo.WithSolution();
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var result = await Sut.ExecuteAsync(_billing, withTests: false, Ct);

        Assert.True(File.Exists(result.ProjectFile));
    }

    [Fact]
    public async Task Removes_the_project_when_it_cannot_be_added_to_the_solution()
    {
        _repo.WithSolution();
        _dotnet.FailWhen = call => call is AddedToSolution { SolutionFolder: "src" };

        await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
        Assert.False(Directory.Exists(_repo.Layout.TestsDir(_billing)));
        Assert.DoesNotContain(_dotnet.Calls, call => call is RemovedFromSolution);
    }

    [Fact]
    public async Task Rolls_back_the_production_project_when_the_test_project_fails()
    {
        var solution = _repo.WithSolution();
        _dotnet.FailWhen = call => call is AddedToSolution { SolutionFolder: "tests" };

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        var projectFile = _repo.Layout.SrcProjectFile(_billing);
        Assert.StartsWith("Simulated SDK failure", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
        Assert.False(Directory.Exists(_repo.Layout.TestsDir(_billing)));
        Assert.Equal(new RemovedFromSolution(solution, projectFile), _dotnet.Calls[^1]);
    }

    [Fact]
    public async Task Reports_a_failed_rollback_so_the_solution_can_be_fixed_manually()
    {
        _repo.WithSolution();
        _dotnet.FailWhen = call => call is AddedToSolution { SolutionFolder: "tests" } or RemovedFromSolution;

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, withTests: true, Ct));

        Assert.Contains("Cleanup also failed", ex.Message);
        Assert.Contains(_repo.Layout.SrcProjectFile(_billing), ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
    }

    [Fact]
    public async Task Rolls_back_when_canceled_midway()
    {
        var solution = _repo.WithSolution();
        using var cts = new CancellationTokenSource();
        _dotnet.FailWhen = call =>
        {
            if (call is AddedToSolution { SolutionFolder: "src" })
                cts.Cancel();
            return false;
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Sut.ExecuteAsync(_billing, withTests: true, cts.Token));

        Assert.False(Directory.Exists(_repo.Layout.SrcDir(_billing)));
        Assert.Equal(new RemovedFromSolution(solution, _repo.Layout.SrcProjectFile(_billing)), _dotnet.Calls[^1]);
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
