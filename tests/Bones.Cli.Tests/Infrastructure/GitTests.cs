using Bones.Cli.Infrastructure;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Infrastructure;

/// <summary>Runs the real git executable.</summary>
public sealed class GitTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();

    private Git Sut => new(new ProcessRunner(), _repo.Layout);

    [Fact]
    public async Task Creates_a_repository_on_branch_main()
    {
        Assert.False(await Sut.IsRepositoryAsync(Ct));

        await Sut.InitAsync(Ct);

        Assert.True(await Sut.IsRepositoryAsync(Ct));
        Assert.Equal("ref: refs/heads/main", File.ReadAllText(Path.Combine(_repo.Root, ".git", "HEAD")).Trim());
    }

    [Fact]
    public async Task Returns_the_configured_user_name()
    {
        await Sut.InitAsync(Ct);
        await new ProcessRunner().RunAsync("git", _repo.Root, ["config", "user.name", "Jane Doe"], new Dictionary<string, string>(), Ct);

        Assert.Equal("Jane Doe", await Sut.GetUserNameAsync(Ct));
    }

    public void Dispose() => _repo.Dispose();
}
