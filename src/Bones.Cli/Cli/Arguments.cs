using System.CommandLine;
using System.CommandLine.Parsing;

using Bones.Cli.Domain;

namespace Bones.Cli.Cli;

/// <summary>
/// Builds arguments and options that parse straight into domain value objects,
/// so invalid input is reported as a regular parse error before any use case runs.
/// </summary>
internal static class Arguments
{
    public static Argument<T> Parsed<T>(string name, string description, Func<string, T> parse)
        where T : class =>
        new(name)
        {
            Description = description,
            CustomParser = result => Parse(result, parse),
        };

    public static Option<T> RequiredOption<T>(string name, string alias, string description, Func<string, T> parse)
        where T : class =>
        new(name, alias)
        {
            Description = description,
            Required = true,
            CustomParser = result => Parse(result, parse),
        };

    private static T? Parse<T>(ArgumentResult result, Func<string, T> parse)
        where T : class
    {
        // Missing values are already reported by the parser's arity check.
        if (result.Tokens.Count == 0)
            return null;

        try
        {
            return parse(result.Tokens[0].Value);
        }
        catch (BonesException ex)
        {
            result.AddError(ex.Message);
            return null;
        }
    }
}
