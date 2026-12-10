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
    private readonly ProjectTarget _billing = ProjectTarget.Parse("Acme.Billing");

    private AddPackage Sut => new(_repo.State, _dotnet);

    [Fact]
    public async Task Adds_a_package_with_an_exact_version_to_a_production_project()
    {
        var project = _repo.WithProductionProject("Acme.Billing");

        var result = await Sut.ExecuteAsync(_serilog, "4.2.0", _billing, force: false, Ct);

        Assert.Equal([new AddedPackage(project, _serilog, "4.2.0")], _dotnet.Calls);
        Assert.Equal(project, result.ProjectFile);
    }

    [Fact]
    public async Task Adds_a_package_to_a_test_project()
    {
        _repo.WithProductionProject("Acme.Billing");
        var testsProject = _repo.WithTestsProject("Acme.Billing");

        await Sut.ExecuteAsync(_serilog, version: null, ProjectTarget.Parse("Acme.Billing.Tests"), force: false, Ct);

        Assert.Equal([new AddedPackage(testsProject, _serilog, null)], _dotnet.Calls);
    }

    [Fact]
    public async Task Reports_the_version_written_to_the_project_without_central_package_management()
    {
        var project = _repo.WithProductionProject("Acme.Billing");
        _dotnet.WhenPackageAdded = _ => File.WriteAllText(project, """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="Serilog" Version="4.3.0" />
              </ItemGroup>
            </Project>
            """);

        var result = await Sut.ExecuteAsync(_serilog, version: null, _billing, force: false, Ct);

        Assert.Equal("4.3.0", result.Version);
        Assert.Null(result.PreviousCentralVersion);
    }

    [Fact]
    public async Task Uses_and_reports_the_version_already_pinned_centrally_when_no_version_is_given()
    {
        _repo.WithProductionProject("Acme.Billing");
        PinCentrally("3.1.1");

        var result = await Sut.ExecuteAsync(_serilog, version: null, _billing, force: false, Ct);

        Assert.Equal("3.1.1", result.Version);
        Assert.Null(result.PreviousCentralVersion);
    }

    [Fact]
    public async Task Allows_the_version_already_pinned_centrally()
    {
        _repo.WithProductionProject("Acme.Billing");
        PinCentrally("3.1.1");

        var result = await Sut.ExecuteAsync(_serilog, "3.1.1", _billing, force: false, Ct);

        Assert.Equal("3.1.1", result.Version);
        Assert.Single(_dotnet.Calls);
    }

    [Fact]
    public async Task Refuses_a_version_that_would_change_the_central_pin_for_every_project()
    {
        _repo.WithProductionProject("Acme.Billing");
        PinCentrally("3.1.1");

        var ex = await Assert.ThrowsAsync<BonesException>(
            () => Sut.ExecuteAsync(_serilog, "4.2.0", _billing, force: false, Ct));

        Assert.Contains("pinned to 3.1.1", ex.Message);
        Assert.Contains("every project", ex.Message);
        Assert.Contains("--force", ex.Message);
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Changes_the_central_pin_with_force_and_reports_the_previous_version()
    {
        _repo.WithProductionProject("Acme.Billing");
        PinCentrally("3.1.1");
        _dotnet.WhenPackageAdded = call => PinCentrally(call.Version!);

        var result = await Sut.ExecuteAsync(_serilog, "4.2.0", _billing, force: true, Ct);

        Assert.Equal("4.2.0", result.Version);
        Assert.Equal("3.1.1", result.PreviousCentralVersion);
    }

    [Fact]
    public async Task Rejects_a_missing_project()
    {
        var ex = await Assert.ThrowsAsync<BonesException>(
            () => Sut.ExecuteAsync(_serilog, version: null, _billing, force: false, Ct));

        Assert.Contains("Project 'Acme.Billing' not found", ex.Message);
        Assert.Empty(_dotnet.Calls);
    }

    private void PinCentrally(string version) =>
        _repo.WithFile("Directory.Packages.props", $"""
            <Project>
              <PropertyGroup>
                <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
              </PropertyGroup>
              <ItemGroup>
                <PackageVersion Include="serilog" Version="{version}" />
              </ItemGroup>
            </Project>
            """);

    public void Dispose() => _repo.Dispose();
}
