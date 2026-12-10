using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class AddReferenceTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly ProjectName _billing = ProjectName.Parse("Acme.Billing");
    private readonly ProjectName _shared = ProjectName.Parse("Acme.Shared");

    private AddReference Sut => new(_repo.State, _dotnet);

    [Fact]
    public async Task Adds_a_reference_between_two_production_projects()
    {
        var billing = _repo.WithProductionProject("Acme.Billing");
        var shared = _repo.WithProductionProject("Acme.Shared");

        await Sut.ExecuteAsync(_billing, _shared, Ct);

        Assert.Equal([new AddedProjectReference(billing, shared)], _dotnet.Calls);
    }

    [Fact]
    public async Task Rejects_a_self_reference()
    {
        _repo.WithProductionProject("Acme.Billing");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, _billing, Ct));

        Assert.Contains("cannot reference itself", ex.Message);
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Rejects_a_missing_target_project()
    {
        _repo.WithProductionProject("Acme.Billing");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_billing, _shared, Ct));

        Assert.Contains("Project 'Acme.Shared' not found", ex.Message);
        Assert.Empty(_dotnet.Calls);
    }

    public void Dispose() => _repo.Dispose();
}
