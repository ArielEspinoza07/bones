using System.ComponentModel;
using System.Diagnostics;

using Bones.Cli.Domain;

namespace Bones.Cli.Infrastructure;

/// <summary>
/// Runs an external tool with captured output. A non-zero exit code becomes a <see cref="BonesException"/>
/// carrying the tool's output; cancellation kills the whole process tree.
/// </summary>
public sealed class ProcessRunner
{
    /// <returns>Trimmed standard output.</returns>
    public async Task<string> RunAsync(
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

        var output = await stdout;
        var error = await stderr;

        if (process.ExitCode != 0)
            throw new BonesException(
                $"'{executable} {string.Join(' ', arguments)}' failed with exit code {process.ExitCode}."
                + Environment.NewLine
                + string.Join(Environment.NewLine, error.Trim(), output.Trim()).Trim());

        return output.Trim();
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
