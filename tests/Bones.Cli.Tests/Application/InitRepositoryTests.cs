using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class InitRepositoryTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly FakeGitHubActions _actions = new();
    private readonly FakeGit _git = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2031, 5, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly SolutionName _name = SolutionName.Parse("Acme");

    private InitRepository Sut => new(_repo.Layout, _repo.State, _dotnet, _actions, _git, _time);

    [Fact]
    public async Task Creates_the_repository_structure_and_the_solution()
    {
        var result = await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var layout = _repo.Layout;
        Assert.True(Directory.Exists(layout.SrcRoot));
        Assert.True(Directory.Exists(layout.TestsRoot));
        Assert.Contains("<ManagePackageVersionsCentrally>true", File.ReadAllText(layout.PackagesPropsFile));
        Assert.Contains("GetPathOfFileAbove('Directory.Build.props'", File.ReadAllText(layout.TestsBuildPropsFile));
        Assert.Contains("<TreatWarningsAsErrors>true", File.ReadAllText(layout.BuildPropsFile));
        Assert.StartsWith("# Acme", File.ReadAllText(layout.ReadmeFile));

        Assert.Equal(layout.SolutionFile(_name), result.SolutionFile);
        Assert.Empty(result.SkippedFiles);
        Assert.Equal(13, result.WrittenFiles.Count);
        Assert.Equal(
            [
                new GotSdkVersion(),
                new ResolvedLatestVersion(PackageId.Parse("xunit.v3")),
                new ResolvedLatestVersion(PackageId.Parse("Microsoft.Testing.Extensions.CodeCoverage")),
                new CreatedGitignore(),
                new CreatedEditorConfig(),
                new CreatedSolution(_name),
            ],
            _dotnet.Calls);
    }

    [Fact]
    public async Task Pins_the_installed_sdk_and_the_testing_platform_in_global_json()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var globalJson = File.ReadAllText(_repo.Layout.GlobalJsonFile);
        Assert.Contains($"\"version\": \"{FakeDotnetCli.Sdk}\"", globalJson);
        Assert.Contains("\"runner\": \"Microsoft.Testing.Platform\"", globalJson);
    }

    [Fact]
    public async Task Targets_the_framework_of_the_installed_sdk()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.Contains("<TargetFramework>net10.0</TargetFramework>", File.ReadAllText(_repo.Layout.BuildPropsFile));
    }

    [Fact]
    public async Task Produces_symbol_packages_for_packable_projects()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var buildProps = File.ReadAllText(_repo.Layout.SrcBuildPropsFile);
        Assert.Contains("<IncludeSymbols>true</IncludeSymbols>", buildProps);
        Assert.Contains("<SymbolPackageFormat>snupkg</SymbolPackageFormat>", buildProps);
    }

    [Fact]
    public async Task Pins_the_resolved_test_package_versions_centrally_and_references_them_without_versions()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var packagesProps = File.ReadAllText(_repo.Layout.PackagesPropsFile);
        Assert.Contains("""    <PackageVersion Include="xunit.v3" Version="9.1.0" />""", packagesProps);
        Assert.Contains(
            """    <PackageVersion Include="Microsoft.Testing.Extensions.CodeCoverage" Version="9.2.0" />""",
            packagesProps);

        var testsProps = File.ReadAllText(_repo.Layout.TestsBuildPropsFile);
        Assert.Contains("""    <PackageReference Include="xunit.v3" />""", testsProps);
        Assert.Contains("""    <PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" />""", testsProps);
    }

    [Fact]
    public async Task Generates_workflows_that_use_the_resolved_action_versions()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var ci = File.ReadAllText(_repo.Layout.CiWorkflowFile);
        Assert.Contains("uses: actions/checkout@v91", ci);
        Assert.Contains("uses: actions/setup-dotnet@v92", ci);
        Assert.Contains("global-json-file: global.json", ci);
        Assert.Contains("dotnet format --verify-no-changes", ci);

        var publish = File.ReadAllText(_repo.Layout.PublishWorkflowFile);
        Assert.Contains("uses: actions/checkout@v91", publish);
        Assert.Contains("uses: NuGet/login@v93", publish);
        Assert.Contains("uses: softprops/action-gh-release@v94", publish);
        Assert.Contains("-p:Version=${{ steps.get_version.outputs.VERSION }}", publish);
    }

    [Fact]
    public async Task Generates_a_ci_workflow_that_checks_formatting_apart_from_the_tests()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var ci = File.ReadAllText(_repo.Layout.CiWorkflowFile).ReplaceLineEndings("\n");
        var formatStart = ci.IndexOf("\n  format:\n", StringComparison.Ordinal);
        var testStart = ci.IndexOf("\n  test:\n", StringComparison.Ordinal);
        Assert.True(formatStart >= 0 && testStart > formatStart, ci);

        var format = ci[formatStart..testStart];
        Assert.Contains("dotnet format --verify-no-changes --no-restore", format);
        Assert.DoesNotContain("dotnet build", format);
        Assert.DoesNotContain("dotnet test", format);

        var test = ci[testStart..];
        Assert.Contains("dotnet build --configuration Release --no-restore", test);
        Assert.Contains("dotnet test --configuration Release --no-build", test);
        Assert.DoesNotContain("dotnet format", test);
    }

    [Fact]
    public async Task Uses_the_annotated_tag_message_as_release_notes()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var publish = File.ReadAllText(_repo.Layout.PublishWorkflowFile);
        Assert.Contains("git fetch --force --depth=1 origin \"refs/tags/$GITHUB_REF_NAME:refs/tags/$GITHUB_REF_NAME\"", publish);
        Assert.Contains("git tag -l --format='%(contents)' \"$GITHUB_REF_NAME\" > release-notes.md", publish);
        Assert.Contains("body_path: release-notes.md", publish);
        Assert.Contains("git tag -a v1.2.3 --cleanup=verbatim -F release-notes.md", publish);
    }

    [Fact]
    public async Task Takes_the_nuget_user_from_a_repository_variable()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.Contains("user: ${{ vars.NUGET_USER }}", File.ReadAllText(_repo.Layout.PublishWorkflowFile));
    }

    [Fact]
    public async Task Keeps_actions_packages_and_the_sdk_updated_with_dependabot()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var dependabot = File.ReadAllText(_repo.Layout.DependabotFile);
        Assert.Contains("package-ecosystem: github-actions", dependabot);
        Assert.Contains("package-ecosystem: nuget", dependabot);
        Assert.Contains("package-ecosystem: dotnet-sdk", dependabot);
    }

    [Fact]
    public async Task Groups_dependabot_updates_so_nuget_prs_do_not_conflict()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var dependabot = File.ReadAllText(_repo.Layout.DependabotFile);
        Assert.Contains("      nuget:\n        patterns:\n          - \"*\"", dependabot);
        Assert.Contains("      github-actions:\n        patterns:\n          - \"*\"", dependabot);
    }

    [Fact]
    public async Task Writes_nothing_when_an_action_version_cannot_be_resolved()
    {
        _actions.MajorVersions.Remove("NuGet/login");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_name, new InitOptions(), Ct));

        Assert.Contains("'NuGet/login'", ex.Message);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_repo.Root));
    }

    [Fact]
    public async Task Writes_nothing_when_a_package_version_cannot_be_resolved()
    {
        _dotnet.LatestVersions.Remove("xunit.v3");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_name, new InitOptions(), Ct));

        Assert.Contains("'xunit.v3'", ex.Message);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_repo.Root));
    }

    [Fact]
    public async Task Keeps_existing_files_and_reports_them_as_skipped()
    {
        var readme = _repo.WithFile("README.md", "my readme");
        var gitignore = _repo.WithFile(".gitignore", "my ignores");

        var result = await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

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

        var result = await Sut.ExecuteAsync(_name, new InitOptions(Overwrite: true), Ct);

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

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_name, new InitOptions(overwrite), Ct));

        Assert.Contains("already contains a solution", ex.Message);
        Assert.False(File.Exists(_repo.Layout.BuildPropsFile));
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Targets_the_latest_lts_framework_when_the_sdk_is_a_standard_term_release()
    {
        var sut = new InitRepository(
            _repo.Layout, _repo.State, new FakeDotnetCli { SdkVersion = "11.0.101" }, _actions, _git, _time);

        await sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.Contains("<TargetFramework>net10.0</TargetFramework>", File.ReadAllText(_repo.Layout.BuildPropsFile));
        Assert.Contains("\"version\": \"11.0.101\"", File.ReadAllText(_repo.Layout.GlobalJsonFile));
    }

    [Fact]
    public async Task Enables_the_recommended_analyzers_and_code_style_in_the_build()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var buildProps = File.ReadAllText(_repo.Layout.BuildPropsFile);
        Assert.Contains("<AnalysisLevel>latest-recommended</AnalysisLevel>", buildProps);
        Assert.Contains("<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>", buildProps);
        Assert.Contains("<LangVersion>latest</LangVersion>", buildProps);
    }

    [Fact]
    public async Task Writes_the_package_settings_for_src_projects()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var srcProps = File.ReadAllText(_repo.Layout.SrcBuildPropsFile);
        Assert.Contains("GetPathOfFileAbove('Directory.Build.props'", srcProps);
        Assert.Contains("<Authors>Jane Doe</Authors>", srcProps);
        Assert.Contains("<PackageLicenseExpression>MIT</PackageLicenseExpression>", srcProps);
        Assert.Contains("<PackageReadmeFile>README.md</PackageReadmeFile>", srcProps);
        Assert.Contains("""<None Include="$(MSBuildThisFileDirectory)..\README.md" Pack="true" PackagePath="\" />""", srcProps);
        Assert.Contains("<PublishRepositoryUrl>true</PublishRepositoryUrl>", srcProps);
        Assert.Contains("<Target Name=\"SetPackageProjectUrlFromRepository\"", srcProps);
        Assert.Contains("Condition=\"'$(PackageProjectUrl)' == '' and '$(ScmRepositoryUrl)' != ''\"", srcProps);
        Assert.Contains("<GenerateDocumentationFile>true</GenerateDocumentationFile>", srcProps);
        Assert.Contains("""<InternalsVisibleTo Include="$(AssemblyName).Tests" />""", srcProps);
        Assert.DoesNotContain("<IncludeSymbols>", File.ReadAllText(_repo.Layout.BuildPropsFile));
    }

    [Fact]
    public async Task Writes_an_mit_license_with_the_current_year_and_the_author()
    {
        var result = await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var license = File.ReadAllText(_repo.Layout.LicenseFile);
        Assert.StartsWith("MIT License", license);
        Assert.Contains("Copyright (c) 2031 Jane Doe", license);
        Assert.Contains(_repo.Layout.LicenseFile, result.WrittenFiles);
    }

    [Fact]
    public async Task Takes_the_author_from_the_option_before_git()
    {
        var result = await Sut.ExecuteAsync(_name, new InitOptions(Author: " Acme Corp <dev> "), Ct);

        Assert.Equal("Acme Corp <dev>", result.Author);
        Assert.Contains("<Authors>Acme Corp &lt;dev&gt;</Authors>", File.ReadAllText(_repo.Layout.SrcBuildPropsFile));
        Assert.Contains("Copyright (c) 2031 Acme Corp <dev>", File.ReadAllText(_repo.Layout.LicenseFile));
    }

    [Fact]
    public async Task Leaves_the_author_out_when_git_has_no_user_name()
    {
        _git.UserName = null;

        var result = await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.Null(result.Author);
        Assert.DoesNotContain("<Authors>", File.ReadAllText(_repo.Layout.SrcBuildPropsFile));
        Assert.Contains("Copyright (c) 2031 The Acme contributors", File.ReadAllText(_repo.Layout.LicenseFile));
    }

    [Fact]
    public async Task Writes_no_license_when_asked()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(License: PackageLicense.None), Ct);

        Assert.False(File.Exists(_repo.Layout.LicenseFile));
        Assert.DoesNotContain("PackageLicenseExpression", File.ReadAllText(_repo.Layout.SrcBuildPropsFile));
    }

    [Fact]
    public async Task Normalizes_line_endings_to_lf_with_gitattributes()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.Contains("* text=auto eol=lf", File.ReadAllText(_repo.Layout.GitAttributesFile));
    }

    [Fact]
    public async Task Allows_underscores_in_test_names_in_the_editorconfig()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.Contains(
            "[tests/**/*.cs]\ndotnet_diagnostic.CA1707.severity = none",
            File.ReadAllText(_repo.Layout.EditorConfigFile));
    }

    [Fact]
    public async Task Keeps_framework_packages_on_their_major_and_prefixes_dependabot_commits()
    {
        await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        var dependabot = File.ReadAllText(_repo.Layout.DependabotFile);
        Assert.Contains("""- dependency-name: "Microsoft.Extensions.*" """.TrimEnd(), dependabot);
        Assert.Contains("""update-types: ["version-update:semver-major"]""", dependabot);
        Assert.Contains("prefix: ci", dependabot);
        Assert.Contains("prefix: build", dependabot);
    }

    [Fact]
    public async Task Creates_a_git_repository()
    {
        var result = await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.True(_git.Initialized);
        Assert.True(result.CreatedGitRepository);
    }

    [Fact]
    public async Task Keeps_an_existing_git_repository()
    {
        _git.IsRepository = true;

        var result = await Sut.ExecuteAsync(_name, new InitOptions(), Ct);

        Assert.False(_git.Initialized);
        Assert.False(result.CreatedGitRepository);
    }

    [Fact]
    public async Task Writes_nothing_when_git_is_missing()
    {
        _git.Missing = true;

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(_name, new InitOptions(), Ct));

        Assert.Contains("git", ex.Message);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_repo.Root));
    }

    public void Dispose() => _repo.Dispose();
}
