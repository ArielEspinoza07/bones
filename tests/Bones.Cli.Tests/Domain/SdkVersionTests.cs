using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Domain;

public class SdkVersionTests
{
    [Theory]
    [InlineData("10.0.404", "net10.0")]
    [InlineData("9.0.100", "net9.0")]
    [InlineData("11.0.100-preview.1.25120.13", "net11.0")]
    [InlineData("10.1.100-rc.2", "net10.1")]
    public void Derives_the_target_framework(string raw, string targetFramework)
    {
        var sdk = SdkVersion.Parse(raw);

        Assert.Equal(targetFramework, sdk.TargetFramework);
        Assert.Equal(raw, sdk.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("10")]
    [InlineData("10.0")]
    [InlineData("v10.0.404")]
    [InlineData("10.0.404 ")]
    [InlineData("The command could not be loaded")]
    public void Rejects_text_that_is_not_an_sdk_version(string raw)
    {
        var ex = Assert.Throws<BonesException>(() => SdkVersion.Parse(raw));

        Assert.Contains("Unrecognized .NET SDK version", ex.Message);
    }
}
