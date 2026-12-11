using System.Globalization;
using System.Text.RegularExpressions;

namespace Bones.Cli.Domain;

/// <summary>
/// Version of the installed .NET SDK, e.g. "10.0.404" or "11.0.100-preview.1.25120.13".
/// Determines the target framework of generated projects: the latest LTS release it can build.
/// </summary>
public sealed partial record SdkVersion
{
    public string Value { get; }
    public int Major { get; }
    public int Minor { get; }

    /// <summary>
    /// Target framework of generated projects: the latest long-term support (LTS) release this SDK builds, e.g.
    /// "net10.0" for SDK 10 and 11. Even majors are LTS and odd majors standard-term (STS): libraries target LTS so
    /// applications on the LTS runtime can use them.
    /// </summary>
    public string TargetFramework => $"net{(Major % 2 == 0 ? Major : Major - 1)}.0";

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
