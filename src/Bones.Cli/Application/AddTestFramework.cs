using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Linq;

using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

public sealed record AddTestFrameworkResult(IReadOnlyList<string> WrittenFiles);

/// <summary>
/// Sets up the shared test framework 'bones init' would have created, for repositories made without it:
/// tests/Directory.Build.props, the test package versions and the Microsoft.Testing.Platform runner.
/// Only runs while tests/ has no projects, because the shared settings apply to every test project.
/// </summary>
public sealed class AddTestFramework(RepositoryLayout layout, RepositoryState state, IDotnetCli dotnet)
{
    private static readonly JsonDocumentOptions ReadOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public async Task<AddTestFrameworkResult> ExecuteAsync(CancellationToken ct)
    {
        state.FindSolutionFile();

        if (!File.Exists(layout.BuildPropsFile))
            throw new BonesException(
                $"'{layout.BuildPropsFile}' not found. tests/Directory.Build.props imports it, and projects created "
                + "by bones take their target framework from it.");

        if (!File.Exists(layout.PackagesPropsFile))
            throw new BonesException(
                $"'{layout.PackagesPropsFile}' not found. bones manages test package versions centrally; "
                + "enable central package management first.");

        if (File.Exists(layout.TestsBuildPropsFile))
            throw new BonesException($"'{layout.TestsBuildPropsFile}' already exists; the test framework is set up.");

        var existingTestProjects = state.TestProjectFiles();
        if (existingTestProjects.Count > 0)
            throw new BonesException(
                $"tests/ already contains {existingTestProjects.Count} project(s) "
                + $"({string.Join(", ", existingTestProjects.Select(Path.GetFileNameWithoutExtension))}). "
                + "Shared test settings would change their framework; create tests/Directory.Build.props by hand "
                + "to match the framework they use.");

        // Resolve and compute everything before touching the disk.
        var testPackages = await Task.WhenAll(Templates.TestPackages.Select(async id =>
            (Id: id, Version: await dotnet.GetLatestPackageVersionAsync(id, ct))));

        var packagesProps = WithPackageVersions(await File.ReadAllTextAsync(layout.PackagesPropsFile, ct), testPackages);
        var globalJson = WithTestingPlatformRunner(
            File.Exists(layout.GlobalJsonFile) ? await File.ReadAllTextAsync(layout.GlobalJsonFile, ct) : null);

        Directory.CreateDirectory(layout.TestsRoot);
        await File.WriteAllTextAsync(layout.TestsBuildPropsFile, Templates.TestsBuildProps(Templates.TestPackages), ct);
        await File.WriteAllTextAsync(layout.PackagesPropsFile, packagesProps, ct);
        await File.WriteAllTextAsync(layout.GlobalJsonFile, globalJson, ct);

        return new AddTestFrameworkResult([layout.TestsBuildPropsFile, layout.PackagesPropsFile, layout.GlobalJsonFile]);
    }

    /// <summary>Adds a PackageVersion for each package not pinned yet; existing versions are left untouched.</summary>
    private static string WithPackageVersions(string packagesProps, IEnumerable<(PackageId Id, string Version)> packages)
    {
        var document = XDocument.Parse(packagesProps);
        var root = document.Root
                   ?? throw new BonesException("Directory.Packages.props has no root element.");
        var ns = root.Name.Namespace;

        var pinned = root.Descendants(ns + "PackageVersion")
            .Select(element => (string?)element.Attribute("Include"))
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Same group the SDK appends to on 'dotnet add package'.
        var group = root.Elements(ns + "ItemGroup").FirstOrDefault(g => g.Elements(ns + "PackageVersion").Any());
        if (group is null)
        {
            group = new XElement(ns + "ItemGroup");
            root.Add(group);
        }

        foreach (var (id, version) in packages.Where(p => !pinned.Contains(p.Id.Value)))
            group.Add(new XElement(ns + "PackageVersion", new XAttribute("Include", id.Value), new XAttribute("Version", version)));

        // The declaration is written as the user had it: a StringWriter would otherwise turn it into utf-16.
        var settings = new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            Indent = true,
            IndentChars = "  ",
            NewLineChars = "\n",
        };

        using var text = new StringWriter();
        if (document.Declaration is not null)
            text.Write(document.Declaration + "\n");

        using (var writer = XmlWriter.Create(text, settings))
            document.Save(writer);

        return text + "\n";
    }

    /// <summary>Sets test.runner, keeping everything else in global.json (e.g. the pinned SDK).</summary>
    private static string WithTestingPlatformRunner(string? globalJson)
    {
        var root = globalJson is null
            ? new JsonObject()
            : JsonNode.Parse(globalJson, documentOptions: ReadOptions) as JsonObject
              ?? throw new BonesException("global.json must contain a JSON object.");

        if (root["test"] is not JsonObject test)
        {
            test = [];
            root["test"] = test;
        }

        test["runner"] = Templates.TestingPlatformRunner;

        return root.ToJsonString(WriteOptions).ReplaceLineEndings("\n") + "\n";
    }
}
