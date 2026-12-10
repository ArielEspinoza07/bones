using System.CommandLine;
using System.CommandLine.Parsing;

using Bones.Cli.Cli.Commands;
using Bones.Cli.Domain;

namespace Bones.Cli.Cli;

/// <summary>
/// The command tree and its error policy: <see cref="BonesException"/> is reported as a one-line message,
/// any other exception is a bug and keeps its stack trace.
/// </summary>
public static class BonesCli
{
    private const int CanceledExitCode = 130;

    public static async Task<int> RunAsync(
        string[] args,
        IServiceProvider services,
        TextWriter output,
        TextWriter error,
        CancellationToken ct = default)
    {
        var configuration = new InvocationConfiguration
        {
            Output = output,
            Error = error,
            EnableDefaultExceptionHandler = false,
        };

        var parseResult = CreateRootCommand(services).Parse(args);

        // Parse errors use the same one-line format as other errors and point to --help instead of printing it.
        if (parseResult.Errors.Count > 0)
        {
            foreach (var parseError in parseResult.Errors)
                await error.WriteLineAsync($"Error: {parseError.Message}");

            await error.WriteLineAsync($"Run '{CommandPath(parseResult.CommandResult)} --help' for usage.");
            return 1;
        }

        try
        {
            return await parseResult.InvokeAsync(configuration, ct);
        }
        catch (BonesException ex)
        {
            await error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
        catch (OperationCanceledException)
        {
            await error.WriteLineAsync("Canceled.");
            return CanceledExitCode;
        }
    }

    /// <summary>"bones add project" for the command the user was invoking.</summary>
    private static string CommandPath(CommandResult command)
    {
        var names = new Stack<string>();
        for (SymbolResult? current = command; current is CommandResult result; current = current.Parent)
            names.Push(result.Command is RootCommand ? ToolName : result.Command.Name);

        return string.Join(' ', names);
    }

    private const string ToolName = "bones";

    private static RootCommand CreateRootCommand(IServiceProvider services) =>
        new("bones — scaffolding for .NET repositories")
        {
            InitCommand.Create(services),
            new Command("add", "Add projects, tests, references or packages to the repository")
            {
                AddProjectCommand.Create(services),
                AddTestsCommand.Create(services),
                AddTestFrameworkCommand.Create(services),
                AddReferenceCommand.Create(services),
                AddPackageCommand.Create(services),
            },
        };
}
