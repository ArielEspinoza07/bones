namespace Bones.Cli.Domain;

/// <summary>
/// Name of a production project in src/. Its test project is derived by appending ".Tests".
/// Each dot-separated segment must be a valid C# identifier, which also rules out path separators.
/// </summary>
public sealed record ProjectName
{
    private const string TestsSuffix = ".Tests";

    public string Value { get; }

    public string TestsName => Value + TestsSuffix;

    private ProjectName(string value) => Value = value;

    /// <exception cref="BonesException">The name is not a valid project name.</exception>
    public static ProjectName Parse(string raw)
    {
        if (!raw.Split('.').All(IsIdentifier))
            throw new BonesException(
                $"'{raw}' is not a valid project name. Use dot-separated identifiers, e.g. 'Acme.Billing'.");

        if (raw.EndsWith(TestsSuffix, StringComparison.Ordinal))
            throw new BonesException(
                $"Do not include the '{TestsSuffix}' suffix in '{raw}'; bones adds it to the test project automatically.");

        return new ProjectName(raw);
    }

    public override string ToString() => Value;

    private static bool IsIdentifier(string segment) =>
        segment.Length > 0
        && (char.IsLetter(segment[0]) || segment[0] == '_')
        && segment.All(c => char.IsLetterOrDigit(c) || c == '_');
}
