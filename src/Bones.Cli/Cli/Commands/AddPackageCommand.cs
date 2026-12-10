using System.CommandLine;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class AddPackageCommand
{
    public static Command Create(IServiceProvider services)
    {
        var packageArg = Arguments.Parsed("package", "NuGet package id", PackageId.Parse);
        var projectOpt = Arguments.RequiredOption(
            "--project", "-p",
            "Target project: 'Acme.Billing' for src/, 'Acme.Billing.Tests' for tests/",
            ProjectTarget.Parse);
        var versionOpt = new Option<string>("--version")
        {
            Description = "Exact package version (default: the version pinned centrally, or the latest stable)",
        };
        var forceOpt = new Option<bool>("--force")
        {
            Description = "Allow changing the version pinned in Directory.Packages.props for every project",
        };

        var command = new Command("package", "Add a NuGet package to a project")
        {
            packageArg,
            projectOpt,
            versionOpt,
            forceOpt,
        };

        command.SetAction(async (parseResult, ct) =>
        {
            var package = parseResult.GetRequiredValue(packageArg);
            var target = parseResult.GetRequiredValue(projectOpt);

            var result = await services.GetRequiredService<AddPackage>().ExecuteAsync(
                package, parseResult.GetValue(versionOpt), target, parseResult.GetValue(forceOpt), ct);

            var output = parseResult.InvocationConfiguration.Output;
            var version = result.Version is null ? "" : $" {result.Version}";
            await output.WriteLineAsync($"Added {package}{version} to '{target}'.");

            if (result.PreviousCentralVersion is not null)
                await output.WriteLineAsync(
                    $"Central version of {package} changed from {result.PreviousCentralVersion} to {result.Version} "
                    + "for every project that references it.");
        });

        return command;
    }
}
