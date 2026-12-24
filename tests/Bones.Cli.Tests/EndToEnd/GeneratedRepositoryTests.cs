using System.Diagnostics;

using Bones.Cli.Cli;
using Bones.Cli.Domain;
using Bones.Cli.Tests.Support;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Tests.EndToEnd;

/// <summary>
/// Drives bones against the real SDK in a temporary directory and checks that the result builds and tests.
/// Slow and needs NuGet access; exclude with: dotnet test -- --filter-not-trait "Category=EndToEnd"
/// </summary>
[Trait("Category", "EndToEnd")]
public sealed class GeneratedRepositoryTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();

    [Fact]
    public async Task A_generated_multi_package_repository_builds_and_runs_its_tests()
    {
        await Bones("init", "Acme");
        await Bones("add", "project", "Acme.Abstractions", "--no-tests");
        await Bones("add", "project", "Acme.Billing");
        await Bones("add", "reference", "Acme.Billing", "Acme.Abstractions");

        _repo.WithFile(Path.Combine("src", "Acme.Abstractions", "IClock.cs"), """
            namespace Acme.Abstractions;

            /// <summary>Provides the current time.</summary>
            public interface IClock
            {
                /// <summary>The current time.</summary>
                DateTimeOffset Now { get; }
            }
            """);
        _repo.WithFile(Path.Combine("src", "Acme.Billing", "Invoice.cs"), """
            using Acme.Abstractions;

            namespace Acme.Billing;

            /// <summary>An invoice.</summary>
            /// <param name="clock">Provides the issue time.</param>
            public sealed class Invoice(IClock clock)
            {
                /// <summary>When the invoice was issued.</summary>
                public DateTimeOffset IssuedAt { get; } = clock.Now;
            }
            """);
        _repo.WithFile(Path.Combine("tests", "Acme.Billing.Tests", "InvoiceTests.cs"), """
            using Acme.Abstractions;

            namespace Acme.Billing.Tests;

            public class InvoiceTests
            {
                private sealed class FixedClock(DateTimeOffset now) : IClock
                {
                    public DateTimeOffset Now => now;
                }

                [Fact]
                public void Is_issued_at_the_current_time()
                {
                    var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

                    Assert.Equal(now, new Invoice(new FixedClock(now)).IssuedAt);
                }
            }
            """);

        // Same checks as the generated CI workflow.
        await Dotnet("restore");
        await Dotnet("build", "--configuration", "Release", "--no-restore");
        await Dotnet("format", "--verify-no-changes", "--no-restore");
        var testOutput = await Dotnet("test", "--configuration", "Release", "--no-build");

        Assert.Contains("succeeded: 1", testOutput);

        // A git repository whose files use LF, also those the SDK edited on Windows.
        Assert.True(Directory.Exists(Path.Combine(_repo.Root, ".git")));
        foreach (var file in new[] { "Acme.slnx", ".editorconfig", ".gitignore", Path.Combine("src", "Acme.Billing", "Acme.Billing.csproj") })
            Assert.DoesNotContain("\r\n", File.ReadAllText(Path.Combine(_repo.Root, file)));
    }

    [Fact]
    public async Task Packs_packages_with_symbols_and_skips_test_projects()
    {
        await Bones("init", "Acme");
        await Bones("add", "project", "Acme.Billing");

        await Dotnet("pack", "--configuration", "Release", "--output", "nupkgs");

        var packages = Directory.GetFiles(Path.Combine(_repo.Root, "nupkgs")).Select(Path.GetFileName).Order();
        Assert.Equal(["Acme.Billing.1.0.0.nupkg", "Acme.Billing.1.0.0.snupkg"], packages);

        // The package carries the README, the MIT license expression and the XML documentation.
        using var package = System.IO.Compression.ZipFile.OpenRead(Path.Combine(_repo.Root, "nupkgs", "Acme.Billing.1.0.0.nupkg"));
        Assert.Contains(package.Entries, e => e.FullName == "README.md");
        Assert.Contains(package.Entries, e => e.FullName == "lib/net10.0/Acme.Billing.xml");
        using var nuspec = new StreamReader(package.GetEntry("Acme.Billing.nuspec")!.Open());
        var metadata = await nuspec.ReadToEndAsync(Ct);
        Assert.Contains("<license type=\"expression\">MIT</license>", metadata);

        // Without a git remote there is no URL to link to.
        Assert.DoesNotContain("<projectUrl>", metadata);
    }

    [Fact]
    public async Task Packages_link_to_the_repository_of_the_git_remote()
    {
        await Bones("init", "Acme");
        await Bones("add", "project", "Acme.Billing");
        await Run("git", "remote", "add", "origin", "https://github.com/acme/billing.git");

        await Dotnet("pack", "src/Acme.Billing", "--configuration", "Release", "--output", "nupkgs");

        using var package = System.IO.Compression.ZipFile.OpenRead(Path.Combine(_repo.Root, "nupkgs", "Acme.Billing.1.0.0.nupkg"));
        using var nuspec = new StreamReader(package.GetEntry("Acme.Billing.nuspec")!.Open());
        var metadata = await nuspec.ReadToEndAsync(Ct);
        Assert.Contains("<projectUrl>https://github.com/acme/billing</projectUrl>", metadata);
        Assert.Contains("url=\"https://github.com/acme/billing.git\"", metadata);
    }

    [Fact]
    public async Task A_repository_not_created_with_bones_gets_a_working_test_framework()
    {
        var sdk = SdkVersion.Parse((await Dotnet("--version")).Trim());
        await Dotnet("new", "sln", "--name", "Legacy", "--format", "slnx");
        _repo.WithFile("Directory.Build.props", $"""
            <Project>
              <PropertyGroup>
                <TargetFramework>{sdk.TargetFramework}</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
              </PropertyGroup>
            </Project>
            """);
        _repo.WithFile("Directory.Packages.props", """
            <Project>
              <PropertyGroup>
                <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
              </PropertyGroup>
            </Project>
            """);
        await Bones("add", "project", "Legacy.Core", "--no-tests");

        await Bones("add", "test-framework");
        await Bones("add", "tests", "Legacy.Core");

        _repo.WithFile(Path.Combine("tests", "Legacy.Core.Tests", "SmokeTests.cs"), """
            namespace Legacy.Core.Tests;

            public class SmokeTests
            {
                [Fact]
                public void Runs() => Assert.True(true);
            }
            """);
        await Dotnet("build");
        var testOutput = await Dotnet("test", "--no-build");

        Assert.Contains("succeeded: 1", testOutput);
    }

    [Fact]
    public async Task Central_package_versions_only_change_on_purpose()
    {
        await Bones("init", "Acme");
        await Bones("add", "project", "Acme.A", "--no-tests");
        await Bones("add", "project", "Acme.B", "--no-tests");
        await Bones("add", "package", "Serilog", "-p", "Acme.A", "--version", "3.1.1");

        // Without --version the SDK keeps the pin; bones must report it instead of "latest".
        var reuse = await Bones("add", "package", "Serilog", "-p", "Acme.B");
        Assert.Contains("Added Serilog 3.1.1 to 'Acme.B'.", reuse);

        // A different version would silently move Acme.A as well.
        var (exitCode, _, error) = await RunBones("add", "package", "Serilog", "-p", "Acme.B", "--version", "4.2.0");
        Assert.Equal(1, exitCode);
        Assert.Contains("pinned to 3.1.1", error);
        Assert.Contains("""<PackageVersion Include="Serilog" Version="3.1.1" />""", File.ReadAllText(_repo.Layout.PackagesPropsFile));

        var forced = await Bones("add", "package", "Serilog", "-p", "Acme.B", "--version", "4.2.0", "--force");
        Assert.Contains("Central version of Serilog changed from 3.1.1 to 4.2.0", forced);
        Assert.Contains("""<PackageVersion Include="Serilog" Version="4.2.0" />""", File.ReadAllText(_repo.Layout.PackagesPropsFile));
    }

    [Fact]
    public async Task Adding_a_package_records_its_version_centrally()
    {
        await Bones("init", "Acme");
        await Bones("add", "project", "Acme.Billing");

        await Bones("add", "package", "Serilog", "-p", "Acme.Billing", "--version", "4.2.0");

        var packagesProps = File.ReadAllText(_repo.Layout.PackagesPropsFile);
        var project = File.ReadAllText(Path.Combine(_repo.Root, "src", "Acme.Billing", "Acme.Billing.csproj"));
        Assert.Contains("""<PackageVersion Include="Serilog" Version="4.2.0" />""", packagesProps);
        Assert.Contains("""<PackageReference Include="Serilog" />""", project);
        Assert.DoesNotContain("Label=", packagesProps); // the SDK appends to the first group, whatever its label
    }

    private async Task<string> Bones(params string[] args)
    {
        var (exitCode, output, error) = await RunBones(args);

        Assert.True(exitCode == 0, $"'bones {string.Join(' ', args)}' failed ({exitCode}):\n{output}{error}");
        return output;
    }

    private async Task<(int ExitCode, string Output, string Error)> RunBones(params string[] args)
    {
        await using var services = new ServiceCollection().AddBones(_repo.Root).BuildServiceProvider();
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = await BonesCli.RunAsync(args, services, output, error, Ct);

        return (exitCode, output.ToString(), error.ToString());
    }

    private Task<string> Dotnet(params string[] args) => Run("dotnet", args);

    private async Task<string> Run(string fileName, params string[] args)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = _repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Environment = { ["DOTNET_NOLOGO"] = "1" },
        };
        foreach (var arg in args)
            startInfo.ArgumentList.Add(arg);

        using var process = Process.Start(startInfo)!;
        var stdout = process.StandardOutput.ReadToEndAsync(Ct);
        var stderr = process.StandardError.ReadToEndAsync(Ct);
        await process.WaitForExitAsync(Ct);
        var output = await stdout + await stderr;

        Assert.True(process.ExitCode == 0, $"'{fileName} {string.Join(' ', args)}' failed ({process.ExitCode}):\n{output}");
        return output;
    }

    public void Dispose() => _repo.Dispose();
}
