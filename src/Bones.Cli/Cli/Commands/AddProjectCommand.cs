using System.CommandLine;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class AddProjectCommand
{
    public static Command Create(IServiceProvider services)
    {
        var nameArg = Arguments.Parsed("name", "Project name, without the .Tests suffix", ProjectName.Parse);
        var noTestsOpt = new Option<bool>("--no-tests")
        {
            Description = "Skip the test project (e.g. for abstractions-only packages)",
        };

        var command = new Command("project", "Create a project in src/ and its test project in tests/")
        {
            nameArg,
            noTestsOpt,
        };

        command.SetAction(async (parseResult, ct) =>
        {
            var result = await services.GetRequiredService<AddProject>()
                .ExecuteAsync(parseResult.GetRequiredValue(nameArg), withTests: !parseResult.GetValue(noTestsOpt), ct);

            var layout = services.GetRequiredService<RepositoryLayout>();
            var output = parseResult.InvocationConfiguration.Output;

            await output.WriteLineAsync($"Created {layout.Display(result.ProjectFile)}");
            if (result.TestsProjectFile is not null)
                await output.WriteLineAsync($"Created {layout.Display(result.TestsProjectFile)}");
        });

        return command;
    }
}
