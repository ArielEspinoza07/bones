using Bones.Cli.Domain;

namespace Bones.Cli.Tests.Domain;

public class ProjectTargetTests
{
    [Fact]
    public void Parses_a_plain_name_as_the_production_project()
    {
        var target = ProjectTarget.Parse("Acme.Billing");

        Assert.Equal(ProjectTarget.Production(ProjectName.Parse("Acme.Billing")), target);
        Assert.False(target.IsTests);
    }

    [Fact]
    public void Parses_a_name_with_the_tests_suffix_as_the_test_project()
    {
        var target = ProjectTarget.Parse("Acme.Billing.Tests");

        Assert.Equal(ProjectTarget.Tests(ProjectName.Parse("Acme.Billing")), target);
        Assert.True(target.IsTests);
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData("../evil.Tests")]
    [InlineData(".Tests")]
    public void Rejects_invalid_names(string raw)
    {
        Assert.Throws<BonesException>(() => ProjectTarget.Parse(raw));
    }

    [Theory]
    [InlineData("Acme.Billing")]
    [InlineData("Acme.Billing.Tests")]
    public void Formats_as_the_project_name(string raw)
    {
        Assert.Equal(raw, ProjectTarget.Parse(raw).ToString());
    }
}
