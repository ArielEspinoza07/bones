namespace Bones.Cli.Domain;

/// <summary>
/// Points at either a production project (src/X) or its test project (tests/X.Tests).
/// </summary>
public sealed record ProjectTarget
{
    public ProjectName Project { get; }
    public bool IsTests { get; }

    private ProjectTarget(ProjectName project, bool isTests)
    {
        Project = project;
        IsTests = isTests;
    }

    public static ProjectTarget Production(ProjectName project) => new(project, isTests: false);

    public static ProjectTarget Tests(ProjectName project) => new(project, isTests: true);

    /// <summary>"Acme.Billing" targets src/Acme.Billing; "Acme.Billing.Tests" targets tests/Acme.Billing.Tests.</summary>
    /// <exception cref="BonesException">The name is not a valid project name.</exception>
    public static ProjectTarget Parse(string raw) =>
        raw.EndsWith(ProjectName.TestsSuffix, StringComparison.Ordinal)
            ? Tests(ProjectName.Parse(raw[..^ProjectName.TestsSuffix.Length]))
            : Production(ProjectName.Parse(raw));

    public override string ToString() => IsTests ? Project.TestsName : Project.Value;
}
