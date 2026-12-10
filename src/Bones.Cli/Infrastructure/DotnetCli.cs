using System.ComponentModel;
using System.Diagnostics;
using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Infrastructure;

/// <summary>
/// Runs the dotnet executable from the repository root, so global.json selects the SDK.
/// Output is captured and only surfaced when a command fails.
/// </summary>
public sealed class DotnetCli(RepositoryLayout layout) : IDotnetCli
{
    public Task<string> GetSdkVersionAsync(CancellationToken ct) =>
        RunAsync(ct, "--version");

    public Task NewSolutionAsync(SolutionName name, CancellationToken ct) =>
        RunAsync(ct, "new", "sln", "--name", name.Value, "--format", "slnx", "--output", layout.Root);

    public Task NewGitignoreAsync(CancellationToken ct) =>
        RunAsync(ct, "new", "gitignore", "--output", layout.Root, "--force");

    public Task NewEditorConfigAsync(CancellationToken ct) =>
        RunAsync(ct, "new", "editorconfig", "--output", layout.Root, "--force");

    public Task AddToSolutionAsync(string solutionFile, string projectFile, string solutionFolder, CancellationToken ct) =>
        RunAsync(ct, "sln", solutionFile, "add", projectFile, "--solution-folder", solutionFolder);

    public Task AddProjectReferenceAsync(string fromProjectFile, string toProjectFile, CancellationToken ct) =>
        RunAsync(ct, "add", fromProjectFile, "reference", toProjectFile);

    public Task AddPackageAsync(string projectFile, PackageId package, string? version, CancellationToken ct) =>
        version is null
            ? RunAsync(ct, "add", projectFile, "package", package.Value)
            : RunAsync(ct, "add", projectFile, "package", package.Value, "--version", version);

    private async Task<string> RunAsync(CancellationToken ct, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = layout.Root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Environment = { ["DOTNET_NOLOGO"] = "1" },
        };

        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Start(startInfo);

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
                $"'dotnet {string.Join(' ', arguments)}' failed with exit code {process.ExitCode}."
                + Environment.NewLine
                + string.Join(Environment.NewLine, error.Trim(), output.Trim()).Trim());

        return output.Trim();
    }

    private static Process Start(ProcessStartInfo startInfo)
    {
        try
        {
            return Process.Start(startInfo)
                   ?? throw new BonesException("Could not start 'dotnet'.");
        }
        catch (Win32Exception ex)
        {
            throw new BonesException(
                $"Could not start 'dotnet': {ex.Message}. Make sure the .NET SDK is installed and on PATH.");
        }
    }
}
