using System.Text.RegularExpressions;

namespace Bones.Cli.Domain;

/// <summary>
/// Name of the repository solution. Becomes a file name, so path separators and other special characters are rejected.
/// </summary>
public sealed partial record SolutionName
{
    public string Value { get; }

    private SolutionName(string value) => Value = value;

    /// <exception cref="BonesException">The name is not a valid solution name.</exception>
    public static SolutionName Parse(string raw)
    {
        if (!ValidName().IsMatch(raw))
            throw new BonesException(
                $"'{raw}' is not a valid solution name. Use letters, digits, '_', and single '.' or '-' separators.");

        return new SolutionName(raw);
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[A-Za-z0-9_]+([.-][A-Za-z0-9_]+)*$")]
    private static partial Regex ValidName();
}
