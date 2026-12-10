using System.Text.RegularExpressions;

namespace Bones.Cli.Domain;

/// <summary>
/// NuGet package identifier, validated with the same rules NuGet applies.
/// </summary>
public sealed partial record PackageId
{
    private const int MaxLength = 100;

    public string Value { get; }

    private PackageId(string value) => Value = value;

    /// <exception cref="BonesException">The identifier is not a valid NuGet package id.</exception>
    public static PackageId Parse(string raw)
    {
        if (raw.Length > MaxLength)
            throw new BonesException($"Package id '{raw}' exceeds the maximum length of {MaxLength} characters.");

        if (!ValidId().IsMatch(raw))
            throw new BonesException(
                $"'{raw}' is not a valid package id. Use letters, digits, '_', and single '.' or '-' separators.");

        return new PackageId(raw);
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^\w+([.-]\w+)*$")]
    private static partial Regex ValidId();
}
