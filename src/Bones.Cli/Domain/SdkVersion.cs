using System.Globalization;
using System.Text.RegularExpressions;

namespace Bones.Cli.Domain;

/// <summary>
/// Version of the installed .NET SDK, e.g. "10.0.404" or "11.0.100-preview.1.25120.13".
/// Determines the target framework of generated projects.
/// </summary>
public sealed partial record SdkVersion
{
    public string Value { get; }
    public int Major { get; }
    public int Minor { get; }

    /// <summary>Target framework moniker matching this SDK, e.g. "net10.0".</summary>
    public string TargetFramework => $"net{Major}.{Minor}";

    private SdkVersion(string value, int major, int minor)
    {
        Value = value;
        Major = major;
        Minor = minor;
    }

    /// <exception cref="BonesException">The text is not an SDK version.</exception>
    public static SdkVersion Parse(string raw)
    {
        var match = VersionPattern().Match(raw);
        if (!match.Success)
            throw new BonesException($"Unrecognized .NET SDK version '{raw}'.");

        return new SdkVersion(
            raw,
            int.Parse(match.Groups["major"].Value, CultureInfo.InvariantCulture),
            int.Parse(match.Groups["minor"].Value, CultureInfo.InvariantCulture));
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^(?<major>\d+)\.(?<minor>\d+)\.\d+(-[0-9A-Za-z.-]+)?$")]
    private static partial Regex VersionPattern();
}
