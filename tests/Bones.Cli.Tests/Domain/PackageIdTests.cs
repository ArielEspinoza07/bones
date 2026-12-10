using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Domain;

public class PackageIdTests
{
    [Theory]
    [InlineData("Serilog")]
    [InlineData("Microsoft.Extensions.Logging")]
    [InlineData("xunit.v3")]
    [InlineData("my-package")]
    [InlineData("My_Package")]
    [InlineData("7z.Libs")]
    public void Parses_valid_ids(string raw)
    {
        Assert.Equal(raw, PackageId.Parse(raw).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("my package")]
    [InlineData("-package")]
    [InlineData("package.")]
    [InlineData("package..core")]
    [InlineData("package.-core")]
    [InlineData("package/core")]
    public void Rejects_invalid_ids(string raw)
    {
        var ex = Assert.Throws<BonesException>(() => PackageId.Parse(raw));

        Assert.Contains("not a valid package id", ex.Message);
    }

    [Fact]
    public void Accepts_an_id_at_the_maximum_length()
    {
        var raw = new string('a', 100);

        Assert.Equal(raw, PackageId.Parse(raw).Value);
    }

    [Fact]
    public void Rejects_an_id_over_the_maximum_length()
    {
        var ex = Assert.Throws<BonesException>(() => PackageId.Parse(new string('a', 101)));

        Assert.Contains("maximum length of 100", ex.Message);
    }
}
