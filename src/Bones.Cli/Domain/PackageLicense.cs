namespace Bones.Cli.Domain;

/// <summary>License of the packages of a generated repository.</summary>
public enum PackageLicense
{
    /// <summary>MIT: a LICENSE file and <c>PackageLicenseExpression</c> MIT.</summary>
    Mit,

    /// <summary>No license file or expression, e.g. for another license or a private repository.</summary>
    None,
}
