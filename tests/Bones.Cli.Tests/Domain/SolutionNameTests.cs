using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Domain;

public class SolutionNameTests
{
    [Theory]
    [InlineData("Acme")]
    [InlineData("acme-platform")]
    [InlineData("Acme.Platform")]
    [InlineData("my_repo2")]
    public void Parses_valid_names(string raw)
    {
        Assert.Equal(raw, SolutionName.Parse(raw).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../evil")]
    [InlineData(@"..\evil")]
    [InlineData("my repo")]
    [InlineData("-acme")]
    [InlineData("acme.")]
    [InlineData("acme:platform")]
    public void Rejects_invalid_names(string raw)
    {
        var ex = Assert.Throws<BonesException>(() => SolutionName.Parse(raw));

        Assert.Contains("not a valid solution name", ex.Message);
    }
}
