using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Domain;

public class ProjectNameTests
{
    [Theory]
    [InlineData("Billing")]
    [InlineData("Acme.Billing")]
    [InlineData("Acme.Billing.Abstractions")]
    [InlineData("_Internal")]
    [InlineData("Acme.Billing2")]
    public void Parses_valid_names(string raw)
    {
        var name = ProjectName.Parse(raw);

        Assert.Equal(raw, name.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("../evil")]
    [InlineData(@"..\evil")]
    [InlineData("Acme/Billing")]
    [InlineData("Acme..Billing")]
    [InlineData(".Acme")]
    [InlineData("Acme.")]
    [InlineData("2Acme")]
    [InlineData("Acme.2Billing")]
    [InlineData("Acme-Billing")]
    [InlineData("Acme Billing")]
    public void Rejects_names_that_are_not_dot_separated_identifiers(string raw)
    {
        var ex = Assert.Throws<BonesException>(() => ProjectName.Parse(raw));

        Assert.Contains("not a valid project name", ex.Message);
    }

    [Fact]
    public void Rejects_names_with_the_tests_suffix()
    {
        var ex = Assert.Throws<BonesException>(() => ProjectName.Parse("Acme.Billing.Tests"));

        Assert.Contains("'.Tests' suffix", ex.Message);
    }

    [Fact]
    public void Derives_the_test_project_name()
    {
        Assert.Equal("Acme.Billing.Tests", ProjectName.Parse("Acme.Billing").TestsName);
    }

    [Fact]
    public void Is_equal_by_value()
    {
        Assert.Equal(ProjectName.Parse("Acme.Billing"), ProjectName.Parse("Acme.Billing"));
    }

    [Fact]
    public void Formats_as_its_value()
    {
        Assert.Equal("Acme.Billing", ProjectName.Parse("Acme.Billing").ToString());
    }
}
