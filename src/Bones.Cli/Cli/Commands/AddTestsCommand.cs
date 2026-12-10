using System.CommandLine;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class AddTestsCommand
{
    public static Command Create(IServiceProvider services)
    {
        var nameArg = Arguments.Parsed("name", "Existing project in src/ to create tests for", ProjectName.Parse);

        var command = new Command("tests", "Create the test project for an existing project") { nameArg };

        command.SetAction(async (parseResult, ct) =>
        {
            var testsProjectFile = await services.GetRequiredService<AddTests>()
                .ExecuteAsync(parseResult.GetRequiredValue(nameArg), ct);

            var layout = services.GetRequiredService<RepositoryLayout>();
            await parseResult.InvocationConfiguration.Output.WriteLineAsync($"Created {layout.Display(testsProjectFile)}");
        });

        return command;
    }
}
