using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class AddTestsTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly ProjectName _billing = ProjectName.Parse("Acme.Billing");

    public AddTestsTests() => _repo.WithTestsBuildProps();

    private AddTests Sut => new(_repo.Layout, _repo.State, _dotnet);

    [Fact]
    public async Task Creates_a_test_project_that_references_the_production_project()
    {
        var solution = _repo.WithSolution();
        _repo.WithProductionProject("Acme.Billing");

        var testsProjectFile = await Sut.ExecuteAsync(_billing, Ct);

        var reference = Path.Combine("..", "..", "src", "Acme.Billing", "Acme.Billing.csproj");
        Assert.Equal(_repo.Layout.TestsProjectFile(_billing), testsProjectFile);
        Assert.Contains($"<ProjectReference Include=\"{reference}\" />", File.ReadAllText(testsProjectFile));
        Assert.Equal([new AddedToSolution(solution, testsProjectFile, "tests")], _dotnet.Calls);
    }

    [Fact]
    public async Task Removes_the_test_project_when_it_cannot_be_added_to_the_solution()
    {
        _repo.WithSolution();
        var productionProject = _repo.WithProductionProject("Acme.Billing");
        _dotnet.FailWhen = call => call is AddedToSolution;

        await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, Ct));

        Assert.False(Directory.Exists(_repo.Layout.TestsDir(_billing)));
        Assert.True(File.Exists(productionProject));
    }

    [Fact]
    public async Task Requires_the_shared_test_settings_of_a_repository_not_created_with_bones()
    {
        _repo.WithSolution();
        _repo.WithProductionProject("Acme.Billing");
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, Ct));

        Assert.Contains("Directory.Build.props' not found", ex.Message);
        Assert.Contains("Run 'bones add test-framework'", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.TestsDir(_billing)));
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Asks_for_hand_written_test_settings_when_other_test_projects_exist()
    {
        _repo.WithSolution();
        _repo.WithProductionProject("Acme.Billing");
        _repo.WithTestsProject("Acme.Shared");
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, Ct));

        Assert.Contains("create it by hand", ex.Message);
        Assert.DoesNotContain("bones add test-framework", ex.Message);
    }

    [Fact]
    public async Task Rejects_a_missing_production_project()
    {
        _repo.WithSolution();

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, Ct));

        Assert.Contains("Project 'Acme.Billing' not found", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.TestsDir(_billing)));
    }

    [Fact]
    public async Task Rejects_an_existing_test_project()
    {
        _repo.WithSolution();
        _repo.WithProductionProject("Acme.Billing");
        var existing = _repo.WithTestsProject("Acme.Billing");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, Ct));

        Assert.Contains("already exists", ex.Message);
        Assert.Equal("<Project />", File.ReadAllText(existing));
        Assert.Empty(_dotnet.Calls);
    }

    public void Dispose() => _repo.Dispose();
}
