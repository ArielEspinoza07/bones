using System.CommandLine;
using System.CommandLine.Parsing;

using Bones.Cli.Application;
using Bones.Cli.Domain;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli.Commands;

internal static class InitCommand
{
    public static Command Create(IServiceProvider services)
    {
        var nameArg = Arguments.Parsed("name", "Solution name", SolutionName.Parse);
        var forceOpt = new Option<bool>("--force")
        {
            Description = "Overwrite existing files such as README.md or .gitignore",
        };
        var authorOpt = new Option<string>("--author")
        {
            Description = "Package author (default: git config user.name)",
        };

        // Parsed by hand, with the default in the description: the parser would print the enum values and the default
        // as declared (Mit), and name the enum type in its error, but they are typed lowercase.
        var licenseOpt = new Option<PackageLicense?>("--license")
        {
            Description = "Package license (default: mit): 'mit' writes LICENSE and PackageLicenseExpression; 'none' writes neither",
            HelpName = "mit|none",
            CustomParser = ParseLicense,
        };
        licenseOpt.CompletionSources.Add("mit", "none");

        var command = new Command("init", "Create the root structure of a new repository")
        {
            nameArg, forceOpt, authorOpt, licenseOpt,
        };

        command.SetAction(async (parseResult, ct) =>
        {
            var name = parseResult.GetRequiredValue(nameArg);
            var options = new InitOptions(
                parseResult.GetValue(forceOpt),
                parseResult.GetValue(authorOpt),
                parseResult.GetValue(licenseOpt) ?? PackageLicense.Mit);

            var result = await services.GetRequiredService<InitRepository>().ExecuteAsync(name, options, ct);

            var layout = services.GetRequiredService<RepositoryLayout>();
            var output = parseResult.InvocationConfiguration.Output;

            foreach (var file in result.WrittenFiles)
                await output.WriteLineAsync($"  wrote    {layout.Display(file)}");

            foreach (var file in result.SkippedFiles)
                await output.WriteLineAsync($"  skipped  {layout.Display(file)} (already exists; use --force to overwrite)");

            if (result.CreatedGitRepository)
                await output.WriteLineAsync("Created a git repository on branch 'main'.");

            if (result.Author is null)
                await output.WriteLineAsync(
                    $"Warning: no package author. Pass --author, or set <Authors> in {layout.Display(layout.SrcBuildPropsFile)}.");

            await output.WriteLineAsync($"Initialized repository '{name}' ({layout.Display(result.SolutionFile)}).");
        });

        return command;
    }

    private static PackageLicense? ParseLicense(ArgumentResult result)
    {
        // A missing value is already reported by the parser's arity check.
        if (result.Tokens.Count == 0)
            return null;

        var value = result.Tokens[0].Value;
        switch (value.ToLowerInvariant())
        {
            case "mit":
                return PackageLicense.Mit;
            case "none":
                return PackageLicense.None;
            default:
                result.AddError($"Unknown license '{value}'; use 'mit' or 'none'.");
                return null;
        }
    }
}
