using Bones.Cli.Domain;
using Bones.Cli.Infrastructure;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Infrastructure;

/// <summary>Runs the real dotnet executable.</summary>
public sealed class DotnetCliTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();

    private DotnetCli Sut => new(_repo.Layout);

    [Fact]
    public async Task Returns_the_sdk_version()
    {
        var version = await Sut.GetSdkVersionAsync(Ct);

        Assert.Matches(@"^\d+\.\d+\.\d+", version);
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

    public void Dispose() => _repo.Dispose();
}
