using Bones.Cli.Application.Ports;
using Bones.Cli.Cli;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Tests.Cli;

public sealed class BonesCliTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();
    private readonly FakeDotnetCli _dotnet = new();
    private readonly FakeGit _git = new();

    public BonesCliTests()
    {
        _repo.WithBuildProps();
        _repo.WithTestsBuildProps();
    }

    [Fact]
    public async Task Init_reports_written_files_and_the_solution()
    {
        // init runs on an empty directory
        File.Delete(_repo.Layout.BuildPropsFile);
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var (exitCode, output, _) = await Run("init", "Acme");

        Assert.Equal(0, exitCode);
        Assert.Contains($"wrote    {Path.Combine("tests", "Directory.Build.props")}", output);
        Assert.Contains("Initialized repository 'Acme' (Acme.slnx).", output);
    }

    [Fact]
    public async Task Init_takes_the_author_and_license_options()
    {
        File.Delete(_repo.Layout.BuildPropsFile);
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var (exitCode, output, _) = await Run("init", "Acme", "--author", "Acme Corp", "--license", "none");

        Assert.Equal(0, exitCode);
        Assert.Contains("<Authors>Acme Corp</Authors>", File.ReadAllText(_repo.Layout.SrcBuildPropsFile));
        Assert.False(File.Exists(_repo.Layout.LicenseFile));
        Assert.Contains("Created a git repository on branch 'main'.", output);
        Assert.DoesNotContain("Warning", output);
    }

    [Fact]
    public async Task Init_warns_when_there_is_no_author()
    {
        File.Delete(_repo.Layout.BuildPropsFile);
        File.Delete(_repo.Layout.TestsBuildPropsFile);
        _git.UserName = null;

        var (exitCode, output, _) = await Run("init", "Acme");

        Assert.Equal(0, exitCode);
        Assert.Contains("Warning: no package author.", output);
        Assert.Contains(Path.Combine("src", "Directory.Build.props"), output);
    }

    [Fact]
    public async Task Init_rejects_an_unknown_license()
    {
        var (exitCode, _, error) = await Run("init", "Acme", "--license", "gpl");

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: Unknown license 'gpl'; use 'mit' or 'none'.", error);
        Assert.False(File.Exists(_repo.Layout.LicenseFile));
    }

    [Fact]
    public async Task Init_defaults_to_the_mit_license()
    {
        File.Delete(_repo.Layout.BuildPropsFile);
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var (exitCode, _, _) = await Run("init", "Acme");

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(_repo.Layout.LicenseFile));
        Assert.Contains("<PackageLicenseExpression>MIT</PackageLicenseExpression>", File.ReadAllText(_repo.Layout.SrcBuildPropsFile));
    }

    [Fact]
    public async Task Init_takes_the_license_in_any_case()
    {
        File.Delete(_repo.Layout.BuildPropsFile);
        File.Delete(_repo.Layout.TestsBuildPropsFile);

        var (exitCode, _, _) = await Run("init", "Acme", "--license", "NONE");

        Assert.Equal(0, exitCode);
        Assert.False(File.Exists(_repo.Layout.LicenseFile));
    }

    [Fact]
    public async Task Init_help_lists_the_licenses_as_they_are_typed()
    {
        var (exitCode, output, _) = await Run("init", "--help");

        Assert.Equal(0, exitCode);
        Assert.Contains("--license <mit|none>", output);
        Assert.Contains("(default: mit)", output);
        Assert.DoesNotContain("Mit", output);
    }

    [Fact]
    public async Task Add_project_creates_the_test_project_by_default()
    {
        _repo.WithSolution();

        var (exitCode, output, _) = await Run("add", "project", "Acme.Billing");

        Assert.Equal(0, exitCode);
        Assert.Contains($"Created {Path.Combine("src", "Acme.Billing", "Acme.Billing.csproj")}", output);
        Assert.Contains($"Created {Path.Combine("tests", "Acme.Billing.Tests", "Acme.Billing.Tests.csproj")}", output);
    }

    [Fact]
    public async Task Add_project_with_no_tests_skips_the_test_project()
    {
        _repo.WithSolution();

        var (exitCode, output, _) = await Run("add", "project", "Acme.Abstractions", "--no-tests");

        Assert.Equal(0, exitCode);
        Assert.DoesNotContain(".Tests", output);
        Assert.False(Directory.Exists(Path.Combine(_repo.Root, "tests", "Acme.Abstractions.Tests")));
    }

    [Fact]
    public async Task Add_package_targets_a_test_project_and_defaults_to_the_latest_version()
    {
        _repo.WithProductionProject("Acme.Billing");
        var testsProject = _repo.WithTestsProject("Acme.Billing");

        var (exitCode, output, _) = await Run("add", "package", "NSubstitute", "-p", "Acme.Billing.Tests");

        Assert.Equal(0, exitCode);
        Assert.Equal([new AddedPackage(testsProject, PackageId.Parse("NSubstitute"), null)], _dotnet.Calls);
        // The fake SDK writes no version, so bones reports none instead of claiming one.
        Assert.Contains("Added NSubstitute to 'Acme.Billing.Tests'.", output);
    }

    [Fact]
    public async Task Add_package_passes_an_explicit_version()
    {
        var project = _repo.WithProductionProject("Acme.Billing");

        var (exitCode, output, _) = await Run("add", "package", "Serilog", "--project", "Acme.Billing", "--version", "4.2.0");

        Assert.Equal(0, exitCode);
        Assert.Equal([new AddedPackage(project, PackageId.Parse("Serilog"), "4.2.0")], _dotnet.Calls);
        Assert.Contains("Added Serilog 4.2.0 to 'Acme.Billing'.", output);
    }

    [Fact]
    public async Task Add_package_refuses_to_change_a_central_pin_without_force()
    {
        _repo.WithProductionProject("Acme.Billing");
        PinSerilogCentrally("3.1.1");

        var (exitCode, _, error) = await Run("add", "package", "Serilog", "-p", "Acme.Billing", "--version", "4.2.0");

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: Serilog is pinned to 3.1.1", error);
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Add_package_with_force_reports_the_changed_central_pin()
    {
        _repo.WithProductionProject("Acme.Billing");
        PinSerilogCentrally("3.1.1");
        _dotnet.WhenPackageAdded = call => PinSerilogCentrally(call.Version!);

        var (exitCode, output, _) = await Run(
            "add", "package", "Serilog", "-p", "Acme.Billing", "--version", "4.2.0", "--force");

        Assert.Equal(0, exitCode);
        Assert.Contains("Added Serilog 4.2.0 to 'Acme.Billing'.", output);
        Assert.Contains("Central version of Serilog changed from 3.1.1 to 4.2.0 for every project", output);
    }

    [Fact]
    public async Task Add_reference_reports_the_new_reference()
    {
        _repo.WithProductionProject("Acme.Billing");
        _repo.WithProductionProject("Acme.Shared");

        var (exitCode, output, _) = await Run("add", "reference", "Acme.Billing", "Acme.Shared");

        Assert.Equal(0, exitCode);
        Assert.Contains("'Acme.Billing' now references 'Acme.Shared'.", output);
    }

    [Fact]
    public async Task Invalid_input_is_a_parse_error_and_nothing_runs()
    {
        _repo.WithSolution();

        var (exitCode, _, error) = await Run("add", "project", "../evil");

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: '../evil' is not a valid project name", error);
        Assert.Empty(_dotnet.Calls);
    }

    [Fact]
    public async Task Parse_errors_point_to_the_help_of_the_invoked_command_instead_of_printing_it()
    {
        var (exitCode, output, error) = await Run("add", "package", "Serilog");

        Assert.Equal(1, exitCode);
        Assert.Equal(
            $"Error: Option '--project' is required.{Environment.NewLine}"
            + $"Run 'bones add package --help' for usage.{Environment.NewLine}",
            error);
        Assert.Empty(output);
    }

    [Fact]
    public async Task Unknown_commands_are_reported_without_printing_help()
    {
        var (exitCode, output, error) = await Run("add", "projet", "Acme.Billing");

        Assert.Equal(1, exitCode);
        Assert.Contains("Error: Unrecognized command or argument 'projet'.", error);
        Assert.EndsWith($"Run 'bones add --help' for usage.{Environment.NewLine}", error);
        Assert.DoesNotContain("Usage:", error + output);
    }

    [Fact]
    public async Task Expected_failures_print_a_single_line_without_stack_trace()
    {
        var (exitCode, _, error) = await Run("add", "project", "Acme.Billing");

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: No solution file found", error);
        Assert.DoesNotContain("   at ", error);
    }

    private void PinSerilogCentrally(string version) =>
        _repo.WithFile("Directory.Packages.props", $"""
            <Project>
              <ItemGroup>
                <PackageVersion Include="Serilog" Version="{version}" />
              </ItemGroup>
            </Project>
            """);

    private async Task<(int ExitCode, string Output, string Error)> Run(params string[] args)
    {
        await using var services = new ServiceCollection()
            .AddBones(_repo.Root)
            .AddSingleton<IDotnetCli>(_dotnet)
            .AddSingleton<IGitHubActions>(new FakeGitHubActions())
            .AddSingleton<IGit>(_git)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = await BonesCli.RunAsync(args, services, output, error, Ct);

        return (exitCode, output.ToString(), error.ToString());
    }

    public void Dispose() => _repo.Dispose();
}
