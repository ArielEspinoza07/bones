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
            Description = "Exact package version (default: latest stable)",
        };

        var command = new Command("package", "Add a NuGet package to a project") { packageArg, projectOpt, versionOpt };

        command.SetAction(async (parseResult, ct) =>
        {
            var package = parseResult.GetRequiredValue(packageArg);
            var target = parseResult.GetRequiredValue(projectOpt);
            var version = parseResult.GetValue(versionOpt);

            await services.GetRequiredService<AddPackage>().ExecuteAsync(package, version, target, ct);

            await parseResult.InvocationConfiguration.Output.WriteLineAsync(
                $"Added {package} {version ?? "(latest)"} to '{target}'.");
        });

        return command;
    }
}
