namespace Bones.Cli.Application.Ports;

/// <summary>Git operations on the repository root.</summary>
/// <remarks>Implementations throw <see cref="Bones.Cli.Domain.BonesException"/> when git is missing or fails.</remarks>
public interface IGit
{
    /// <summary>Whether the repository root is already inside a git work tree, e.g. a cloned repository.</summary>
    Task<bool> IsRepositoryAsync(CancellationToken ct);

    /// <summary>Creates a git repository whose first branch is <c>main</c>, the branch the generated workflows run on.</summary>
    Task InitAsync(CancellationToken ct);

    /// <summary>The configured <c>user.name</c>, or <c>null</c> when it is not set.</summary>
    Task<string?> GetUserNameAsync(CancellationToken ct);
}
