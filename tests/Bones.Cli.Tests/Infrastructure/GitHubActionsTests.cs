using Bones.Cli.Domain;
using Bones.Cli.Infrastructure;
using Bones.Cli.Tests.Support;

namespace Bones.Cli.Tests.Infrastructure;

/// <summary>Runs the real git executable against github.com.</summary>
[Trait("Category", "EndToEnd")]
public sealed class GitHubActionsTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TempRepository _repo = new();

    private GitHubActions Sut => new(new ProcessRunner(), _repo.Layout);

    [Fact]
    public async Task Resolves_the_latest_major_tag_of_an_action()
    {
        var version = await Sut.GetLatestMajorVersionAsync("actions/checkout", Ct);

        Assert.Matches(@"^v\d+$", version);
        Assert.True(int.Parse(version[1..]) >= 4);
    }

    [Fact]
    public async Task Fails_for_an_action_that_does_not_exist_without_prompting_for_credentials()
    {
        await Assert.ThrowsAsync<BonesException>(
            () => Sut.GetLatestMajorVersionAsync("actions/bones-action-that-does-not-exist", Ct));
    }

    public void Dispose() => _repo.Dispose();
}
