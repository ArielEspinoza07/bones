using System.CommandLine;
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

        try
        {
            return await CreateRootCommand(services).Parse(args).InvokeAsync(configuration, ct);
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

    private static RootCommand CreateRootCommand(IServiceProvider services) =>
        new("bones — scaffolding for .NET repositories")
        {
            InitCommand.Create(services),
            new Command("add", "Add projects, tests, references or packages to the repository")
            {
                AddProjectCommand.Create(services),
                AddTestsCommand.Create(services),
                AddReferenceCommand.Create(services),
                AddPackageCommand.Create(services),
            },
        };
}
