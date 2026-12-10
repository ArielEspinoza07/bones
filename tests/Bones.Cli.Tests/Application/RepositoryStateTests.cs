using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class RepositoryStateTests : IDisposable
{
    private readonly TempRepository _repo = new();

    [Fact]
    public void Finds_the_single_solution_file()
    {
        var solution = _repo.WithSolution();

        Assert.Equal(solution, _repo.State.FindSolutionFile());
        Assert.True(_repo.State.HasSolution());
    }

    [Fact]
    public void Finds_a_classic_sln_file()
    {
        var solution = _repo.WithFile("Acme.sln", "");

        Assert.Equal(solution, _repo.State.FindSolutionFile());
    }

    [Fact]
    public void Fails_when_there_is_no_solution()
    {
        var ex = Assert.Throws<BonesException>(() => _repo.State.FindSolutionFile());

        Assert.Contains("Run 'bones init' first", ex.Message);
        Assert.False(_repo.State.HasSolution());
    }

    [Fact]
    public void Fails_when_there_are_several_solutions()
    {
        _repo.WithFile("Acme.slnx", "");
        _repo.WithFile("Acme.sln", "");

        var ex = Assert.Throws<BonesException>(() => _repo.State.FindSolutionFile());

        Assert.Contains("Found 2 solution files", ex.Message);
    }

    [Fact]
    public void Returns_the_file_of_an_existing_project()
    {
        var project = _repo.WithTestsProject("Acme.Billing");

        var found = _repo.State.RequireProjectFile(ProjectTarget.Parse("Acme.Billing.Tests"));

        Assert.Equal(project, found);
    }

    [Fact]
    public void Fails_for_a_missing_project()
    {
        var ex = Assert.Throws<BonesException>(
            () => _repo.State.RequireProjectFile(ProjectTarget.Parse("Acme.Billing")));

        Assert.Contains("Project 'Acme.Billing' not found", ex.Message);
    }

    public void Dispose() => _repo.Dispose();
}
