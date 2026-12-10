using Bones.Cli.Domain;

namespace Bones.Cli.Cli;

internal static class RepositoryLayoutDisplay
{
    /// <summary>Path relative to the repository root, for console output.</summary>
    public static string Display(this RepositoryLayout layout, string path) =>
        Path.GetRelativePath(layout.Root, path);
}
