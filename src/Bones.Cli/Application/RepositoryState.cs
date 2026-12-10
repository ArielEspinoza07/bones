using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <summary>
/// Answers questions about what currently exists on disk, turning missing pieces into user-facing errors.
/// </summary>
public sealed class RepositoryState(RepositoryLayout layout)
{
    private static readonly string[] SolutionExtensions = [".slnx", ".sln"];

    public bool HasSolution() => SolutionFiles().Count > 0;

    /// <exception cref="BonesException">There is no solution file, or more than one.</exception>
    public string FindSolutionFile() => SolutionFiles() switch
    {
        [var single] => single,
        [] => throw new BonesException($"No solution file found in '{layout.Root}'. Run 'bones init' first."),
        var many => throw new BonesException(
            $"Found {many.Count} solution files in '{layout.Root}'; bones expects exactly one."),
    };

    /// <exception cref="BonesException">The project does not exist.</exception>
    public string RequireProjectFile(ProjectTarget target)
    {
        var projectFile = layout.ProjectFile(target);

        return File.Exists(projectFile)
            ? projectFile
            : throw new BonesException($"Project '{target}' not found at '{projectFile}'.");
    }

    // Filtered by extension on purpose: on Windows the pattern "*.sln" also matches ".slnx".
    private List<string> SolutionFiles() =>
        Directory.EnumerateFiles(layout.Root)
            .Where(file => SolutionExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToList();
}
