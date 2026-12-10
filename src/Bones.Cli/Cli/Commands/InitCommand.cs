using System.CommandLine;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class InitCommand
{
    public static Command Create(IServiceProvider services)
    {
        var nameArg = Arguments.Parsed("name", "Solution name", SolutionName.Parse);
        var forceOpt = new Option<bool>("--force")
        {
            Description = "Overwrite existing files such as README.md or .gitignore",
        };

        var command = new Command("init", "Create the root structure of a new repository") { nameArg, forceOpt };

        command.SetAction(async (parseResult, ct) =>
        {
            var name = parseResult.GetRequiredValue(nameArg);
            var result = await services.GetRequiredService<InitRepository>()
                .ExecuteAsync(name, parseResult.GetValue(forceOpt), ct);

            var layout = services.GetRequiredService<RepositoryLayout>();
            var output = parseResult.InvocationConfiguration.Output;

            foreach (var file in result.WrittenFiles)
                await output.WriteLineAsync($"  wrote    {layout.Display(file)}");

            foreach (var file in result.SkippedFiles)
                await output.WriteLineAsync($"  skipped  {layout.Display(file)} (already exists; use --force to overwrite)");

            await output.WriteLineAsync($"Initialized repository '{name}' ({layout.Display(result.SolutionFile)}).");
        });

        return command;
    }
}
