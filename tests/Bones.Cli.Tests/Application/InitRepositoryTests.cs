using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class InitRepositoryTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly SolutionName _name = SolutionName.Parse("Acme");

    private InitRepository Sut => new(_repo.Layout, _repo.State, _dotnet);

    [Fact]
    public async Task Creates_the_repository_structure_and_the_solution()
    {
        var result = await Sut.ExecuteAsync(_name, overwrite: false, Ct);

        var layout = _repo.Layout;
        Assert.True(Directory.Exists(layout.SrcRoot));
        Assert.True(Directory.Exists(layout.TestsRoot));
        Assert.Contains("<ManagePackageVersionsCentrally>true", File.ReadAllText(layout.PackagesPropsFile));
        Assert.Contains("GetPathOfFileAbove('Directory.Build.props'", File.ReadAllText(layout.TestsBuildPropsFile));
        Assert.Contains("<TreatWarningsAsErrors>true", File.ReadAllText(layout.BuildPropsFile));
        Assert.StartsWith("# Acme", File.ReadAllText(layout.ReadmeFile));

        Assert.Equal(layout.SolutionFile(_name), result.SolutionFile);
        Assert.Empty(result.SkippedFiles);
        Assert.Equal(7, result.WrittenFiles.Count);
        Assert.Equal(
            [new GotSdkVersion(), new CreatedGitignore(), new CreatedEditorConfig(), new CreatedSolution(_name)],
            _dotnet.Calls);
    }

    [Fact]
    public async Task Pins_the_current_sdk_and_the_testing_platform_in_global_json()
    {
        await Sut.ExecuteAsync(_name, overwrite: false, Ct);

        var globalJson = File.ReadAllText(_repo.Layout.GlobalJsonFile);
        Assert.Contains($"\"version\": \"{FakeDotnetCli.SdkVersion}\"", globalJson);
        Assert.Contains("\"runner\": \"Microsoft.Testing.Platform\"", globalJson);
    }

    [Fact]
    public async Task Keeps_existing_files_and_reports_them_as_skipped()
    {
        var readme = _repo.WithFile("README.md", "my readme");
        var gitignore = _repo.WithFile(".gitignore", "my ignores");

        var result = await Sut.ExecuteAsync(_name, overwrite: false, Ct);

        Assert.Equal("my readme", File.ReadAllText(readme));
        Assert.Equal("my ignores", File.ReadAllText(gitignore));
        Assert.Equal([readme, gitignore], result.SkippedFiles);
        Assert.DoesNotContain(new CreatedGitignore(), _dotnet.Calls);
    }

    [Fact]
    public async Task Overwrites_existing_files_when_asked()
    {
        var readme = _repo.WithFile("README.md", "my readme");
        _repo.WithFile(".gitignore", "my ignores");

        var result = await Sut.ExecuteAsync(_name, overwrite: true, Ct);

        Assert.StartsWith("# Acme", File.ReadAllText(readme));
        Assert.Contains(new CreatedGitignore(), _dotnet.Calls);
        Assert.Empty(result.SkippedFiles);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refuses_to_run_on_a_repository_that_already_has_a_solution(bool overwrite)
    {
        _repo.WithSolution("Existing");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_name, overwrite, Ct));

        Assert.Contains("already contains a solution", ex.Message);
        Assert.False(File.Exists(_repo.Layout.BuildPropsFile));
        Assert.Empty(_dotnet.Calls);
    }

    public void Dispose() => _repo.Dispose();
}
