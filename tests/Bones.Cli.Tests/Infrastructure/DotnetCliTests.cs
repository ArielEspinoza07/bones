using Bones.Cli.Domain;
using Bones.Cli.Infrastructure;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Infrastructure;

/// <summary>Runs the real dotnet executable.</summary>
public sealed class DotnetCliTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();

    private DotnetCli Sut => new(new ProcessRunner(), _repo.Layout);

    [Fact]
    public async Task Returns_the_sdk_version()
    {
        var sdk = await Sut.GetSdkVersionAsync(Ct);

        Assert.True(sdk.Major >= 10);
        Assert.Matches(@"^net\d+\.\d+$", sdk.TargetFramework);
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public async Task Resolves_the_latest_stable_version_from_nuget()
    {
        var version = await Sut.GetLatestPackageVersionAsync(PackageId.Parse("xunit.v3"), Ct);

        Assert.Matches(@"^\d+\.\d+\.\d+$", version);
        Assert.True(Version.Parse(version) >= new Version(3, 0, 0));
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public async Task Fails_for_a_package_that_does_not_exist()
    {
        var ex = await Assert.ThrowsAsync<BonesException>(
            () => Sut.GetLatestPackageVersionAsync(PackageId.Parse("Bones.Package.That.Does.Not.Exist"), Ct));

        Assert.Contains("No stable version of 'Bones.Package.That.Does.Not.Exist'", ex.Message);
    }

    [Fact]
    public async Task Turns_a_failed_command_into_a_bones_exception_with_the_sdk_output()
    {
        var missingProject = Path.Combine(_repo.Root, "Missing.csproj");

        var ex = await Assert.ThrowsAsync<BonesException>(
            () => Sut.AddPackageAsync(missingProject, PackageId.Parse("Serilog"), "4.2.0", Ct));

        Assert.Contains("failed with exit code", ex.Message);
        Assert.Contains("Missing.csproj", ex.Message);
    }

    [Fact]
    public async Task Creates_an_slnx_solution_in_the_repository_root()
    {
        var name = SolutionName.Parse("Acme");

        await Sut.NewSolutionAsync(name, Ct);

        Assert.True(File.Exists(_repo.Layout.SolutionFile(name)));
    }

    [Fact]
    public async Task Adds_and_removes_a_project_from_the_solution()
    {
        var name = SolutionName.Parse("Acme");
        await Sut.NewSolutionAsync(name, Ct);
        var solution = _repo.Layout.SolutionFile(name);
        var project = _repo.WithFile(Path.Combine("src", "Acme.Billing", "Acme.Billing.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk" />""");

        await Sut.AddToSolutionAsync(solution, project, "src", Ct);
        Assert.Contains("Acme.Billing.csproj", File.ReadAllText(solution));

        await Sut.RemoveFromSolutionAsync(solution, project, Ct);
        Assert.DoesNotContain("Acme.Billing.csproj", File.ReadAllText(solution));
    }

    public void Dispose() => _repo.Dispose();
}
