using System.CommandLine;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class AddReferenceCommand
{
    public static Command Create(IServiceProvider services)
    {
        var fromArg = Arguments.Parsed("from", "Project in src/ that gets the reference", ProjectName.Parse);
        var toArg = Arguments.Parsed("to", "Project in src/ being referenced", ProjectName.Parse);

        var command = new Command("reference", "Add a project reference between two projects in src/") { fromArg, toArg };

        command.SetAction(async (parseResult, ct) =>
        {
            var from = parseResult.GetRequiredValue(fromArg);
            var to = parseResult.GetRequiredValue(toArg);

            await services.GetRequiredService<AddReference>().ExecuteAsync(from, to, ct);

            await parseResult.InvocationConfiguration.Output.WriteLineAsync($"'{from}' now references '{to}'.");
        });

        return command;
    }
}
