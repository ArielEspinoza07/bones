using Bones.Cli.Application;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Application;

public sealed class AddTestFrameworkTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string PackagesProps = """
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
          </PropertyGroup>
          <ItemGroup>
            <PackageVersion Include="Serilog" Version="4.2.0" />
          </ItemGroup>
        </Project>
        """;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();

    private AddTestFramework Sut => new(_repo.Layout, _repo.State, _dotnet);

    [Fact]
    public async Task Writes_the_shared_test_settings_and_pins_the_resolved_versions_next_to_existing_ones()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps);

        var result = await Sut.ExecuteAsync(Ct);

        var layout = _repo.Layout;
        Assert.Contains("""<PackageReference Include="xunit.v3" />""", File.ReadAllText(layout.TestsBuildPropsFile));

        var packagesProps = File.ReadAllText(layout.PackagesPropsFile);
        Assert.Contains("""<PackageVersion Include="Serilog" Version="4.2.0" />""", packagesProps);
        Assert.Contains("""<PackageVersion Include="xunit.v3" Version="9.1.0" />""", packagesProps);
        Assert.Contains(
            """<PackageVersion Include="Microsoft.Testing.Extensions.CodeCoverage" Version="9.2.0" />""",
            packagesProps);
        Assert.Single(System.Xml.Linq.XDocument.Parse(packagesProps).Root!.Elements("ItemGroup"));

        Assert.Equal([layout.TestsBuildPropsFile, layout.PackagesPropsFile, layout.GlobalJsonFile], result.WrittenFiles);
    }

    [Fact]
    public async Task Keeps_a_version_the_repository_already_pins()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps.Replace(
            """<PackageVersion Include="Serilog" Version="4.2.0" />""",
            """<PackageVersion Include="xunit.v3" Version="3.0.0" />"""));

        await Sut.ExecuteAsync(Ct);

        var packagesProps = File.ReadAllText(_repo.Layout.PackagesPropsFile);
        Assert.Contains("""<PackageVersion Include="xunit.v3" Version="3.0.0" />""", packagesProps);
        Assert.DoesNotContain("9.1.0", packagesProps);
    }

    [Fact]
    public async Task Adds_the_testing_platform_runner_and_keeps_the_pinned_sdk()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps);
        _repo.WithFile("global.json", """
            {
              // pinned by the team
              "sdk": { "version": "10.0.404", "rollForward": "latestFeature" },
            }
            """);

        await Sut.ExecuteAsync(Ct);

        var globalJson = File.ReadAllText(_repo.Layout.GlobalJsonFile);
        Assert.Contains("\"version\": \"10.0.404\"", globalJson);
        Assert.Contains("\"runner\": \"Microsoft.Testing.Platform\"", globalJson);
    }

    [Fact]
    public async Task Creates_global_json_when_missing()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps);

        await Sut.ExecuteAsync(Ct);

        Assert.Contains("\"runner\": \"Microsoft.Testing.Platform\"", File.ReadAllText(_repo.Layout.GlobalJsonFile));
    }

    [Fact]
    public async Task Refuses_when_tests_already_contain_projects_because_their_framework_would_change()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps);
        _repo.WithTestsProject("Acme.Billing");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(Ct));

        Assert.Contains("already contains 1 project(s) (Acme.Billing.Tests)", ex.Message);
        AssertNothingWritten();
    }

    [Fact]
    public async Task Refuses_when_the_shared_test_settings_already_exist()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps);
        _repo.WithTestsBuildProps();

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(Ct));

        Assert.Contains("already exists", ex.Message);
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Requires_the_root_build_props_that_the_test_settings_import()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Packages.props", PackagesProps);

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(Ct));

        Assert.Contains("tests/Directory.Build.props imports it", ex.Message);
        AssertNothingWritten();
    }

    [Fact]
    public async Task Requires_central_package_management()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");

        var ex = await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(Ct));

        Assert.Contains("central package management", ex.Message);
        Assert.False(Directory.Exists(_repo.Layout.TestsRoot));
    }

    [Fact]
    public async Task Writes_nothing_when_a_package_version_cannot_be_resolved()
    {
        _repo.WithSolution();
        _repo.WithFile("Directory.Build.props", "<Project />");
        _repo.WithFile("Directory.Packages.props", PackagesProps);
        _dotnet.LatestVersions.Remove("xunit.v3");

        await Assert.ThrowsAsync<BonesException>(() => Sut.ExecuteAsync(Ct));

        AssertNothingWritten();
    }

    private void AssertNothingWritten()
    {
        Assert.False(File.Exists(_repo.Layout.TestsBuildPropsFile));
        Assert.False(File.Exists(_repo.Layout.GlobalJsonFile));
        Assert.Equal(PackagesProps, File.ReadAllText(_repo.Layout.PackagesPropsFile));
    }

    public void Dispose() => _repo.Dispose();
}
