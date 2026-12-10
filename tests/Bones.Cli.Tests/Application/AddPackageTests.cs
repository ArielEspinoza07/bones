using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class AddPackageTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly PackageId _serilog = PackageId.Parse("Serilog");

    private AddPackage Sut => new(_repo.State, _dotnet);

    [Fact]
    public async Task Adds_a_package_with_an_exact_version_to_a_production_project()
    {
        var project = _repo.WithProductionProject("Acme.Billing");

        await Sut.ExecuteAsync(_serilog, "4.2.0", ProjectTarget.Parse("Acme.Billing"), Ct);

        Assert.Equal([new AddedPackage(project, _serilog, "4.2.0")], _dotnet.Calls);
    }

    [Fact]
    public async Task Adds_a_package_to_a_test_project()
    {
        _repo.WithProductionProject("Acme.Billing");
        var testsProject = _repo.WithTestsProject("Acme.Billing");

        await Sut.ExecuteAsync(_serilog, version: null, ProjectTarget.Parse("Acme.Billing.Tests"), Ct);

        Assert.Equal([new AddedPackage(testsProject, _serilog, null)], _dotnet.Calls);
    }

    [Fact]
    public async Task Rejects_a_missing_project()
    {
        var ex = await Assert.ThrowsAsync<BonesException>(
            () => Sut.ExecuteAsync(_serilog, version: null, ProjectTarget.Parse("Acme.Billing"), Ct));

        Assert.Contains("Project 'Acme.Billing' not found", ex.Message);
        Assert.Empty(_dotnet.Calls);
    }

    public void Dispose() => _repo.Dispose();
}
