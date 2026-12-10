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
        Assert.Contains("Added NSubstitute (latest) to 'Acme.Billing.Tests'.", output);
    }

    [Fact]
    public async Task Add_package_passes_an_explicit_version()
    {
        var project = _repo.WithProductionProject("Acme.Billing");

        var (exitCode, _, _) = await Run("add", "package", "Serilog", "--project", "Acme.Billing", "--version", "4.2.0");

        Assert.Equal(0, exitCode);
        Assert.Equal([new AddedPackage(project, PackageId.Parse("Serilog"), "4.2.0")], _dotnet.Calls);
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

    private async Task<(int ExitCode, string Output, string Error)> Run(params string[] args)
    {
        await using var services = new ServiceCollection()
            .AddBones(_repo.Root)
            .AddSingleton<IDotnetCli>(_dotnet)
            .AddSingleton<IGitHubActions>(new FakeGitHubActions())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = await BonesCli.RunAsync(args, services, output, error, Ct);

        return (exitCode, output.ToString(), error.ToString());
    }

    public void Dispose() => _repo.Dispose();
}
