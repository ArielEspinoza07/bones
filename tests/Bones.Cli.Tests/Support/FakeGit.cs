using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Support;

/// <summary>A git that reports a configurable state and records whether a repository was created.</summary>
public sealed class FakeGit : IGit
{
    public bool IsRepository { get; set; }

    public string? UserName { get; set; } = "Jane Doe";

    public bool Initialized { get; private set; }

    /// <summary>Fails every call like a git that is not installed.</summary>
    public bool Missing { get; set; }

    public Task<bool> IsRepositoryAsync(CancellationToken ct) => Answer(IsRepository);

    public Task InitAsync(CancellationToken ct)
    {
        Initialized = true;
        return Answer(true);
    }

    public Task<string?> GetUserNameAsync(CancellationToken ct) => Answer(UserName);

    private Task<T> Answer<T>(T value) =>
        Missing
            ? Task.FromException<T>(new BonesException("Could not start 'git'. Make sure it is installed and on PATH."))
            : Task.FromResult(value);
}
