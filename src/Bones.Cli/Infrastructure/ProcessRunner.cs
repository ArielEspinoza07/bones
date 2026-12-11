using System.ComponentModel;
using System.Diagnostics;

using Bones.Cli.Domain;

namespace Bones.Cli.Infrastructure;

/// <param name="Output">Trimmed standard output.</param>
/// <param name="Error">Trimmed standard error.</param>
public sealed record ProcessResult(int ExitCode, string Output, string Error);

/// <summary>
/// Runs an external tool with captured output. Cancellation kills the whole process tree; a tool that cannot be
/// started becomes a <see cref="BonesException"/>.
/// </summary>
public sealed class ProcessRunner
{
    /// <summary>Runs a tool; a non-zero exit code becomes a <see cref="BonesException"/> carrying its output.</summary>
    /// <returns>Trimmed standard output.</returns>
    public async Task<string> RunAsync(
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken ct)
    {
        var result = await ExecuteAsync(executable, workingDirectory, arguments, environment, ct);

        if (result.ExitCode != 0)
            throw new BonesException(
                $"'{executable} {string.Join(' ', arguments)}' failed with exit code {result.ExitCode}."
                + Environment.NewLine
                + string.Join(Environment.NewLine, result.Error, result.Output).Trim());

        return result.Output;
    }

    /// <summary>Runs a tool and returns its exit code, for tools whose non-zero codes are answers, not failures.</summary>
    public async Task<ProcessResult> ExecuteAsync(
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken ct)
    {
        var startInfo = new ProcessStartInfo(executable)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        foreach (var (name, value) in environment)
            startInfo.Environment[name] = value;

        using var process = Start(startInfo, executable);

        var stdout = process.StandardOutput.ReadToEndAsync(ct);
        var stderr = process.StandardError.ReadToEndAsync(ct);

        try
        {
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return new ProcessResult(process.ExitCode, (await stdout).Trim(), (await stderr).Trim());
    }

    private static Process Start(ProcessStartInfo startInfo, string executable)
    {
        try
        {
            return Process.Start(startInfo)
                   ?? throw new BonesException($"Could not start '{executable}'.");
        }
        catch (Win32Exception ex)
        {
            throw new BonesException(
                $"Could not start '{executable}': {ex.Message}. Make sure it is installed and on PATH.");
        }
    }
}
