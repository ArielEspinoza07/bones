using System.CommandLine;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class AddTestFrameworkCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command(
            "test-framework",
            "Set up shared test settings (xunit.v3 on Microsoft.Testing.Platform) in a repository without test projects");

        command.SetAction(async (parseResult, ct) =>
        {
            var result = await services.GetRequiredService<AddTestFramework>().ExecuteAsync(ct);

            var layout = services.GetRequiredService<RepositoryLayout>();
            var output = parseResult.InvocationConfiguration.Output;

            foreach (var file in result.WrittenFiles)
                await output.WriteLineAsync($"  wrote    {layout.Display(file)}");

            await output.WriteLineAsync("Test framework ready. Create test projects with 'bones add tests <project>'.");
        });

        return command;
    }
}
