using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <summary>
/// Contents of the files bones writes. Nothing version-specific lives here: the target framework comes from
/// the installed SDK and package versions are resolved from NuGet when the repository is initialized.
/// Project files stay minimal; shared settings live in the Directory.*.props files.
/// </summary>
internal static class Templates
{
    /// <summary>Packages every test project gets through tests/Directory.Build.props.</summary>
    public static readonly IReadOnlyList<PackageId> TestPackages =
    [
        PackageId.Parse("xunit.v3"),
        PackageId.Parse("Microsoft.Testing.Extensions.CodeCoverage"),
    ];

    public const string ProductionProject = """
        <Project Sdk="Microsoft.NET.Sdk">
        </Project>

        """;

    public static string TestProject(string relativeProductionProjectPath) => $"""
        <Project Sdk="Microsoft.NET.Sdk">

          <ItemGroup>
            <ProjectReference Include="{relativeProductionProjectPath}" />
          </ItemGroup>

        </Project>

        """;

    public static string BuildProps(SdkVersion sdk) => $"""
        <Project>
          <!-- Common settings for every project in the repository -->
          <PropertyGroup>
            <TargetFramework>{sdk.TargetFramework}</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
          </PropertyGroup>

          <!-- Packaging: symbol packages (.snupkg) for every packable project -->
          <PropertyGroup>
            <IncludeSymbols>true</IncludeSymbols>
            <SymbolPackageFormat>snupkg</SymbolPackageFormat>
            <EmbedUntrackedSources>true</EmbedUntrackedSources>
          </PropertyGroup>
        </Project>

        """;

    // One unlabeled ItemGroup: 'dotnet add package' appends every new PackageVersion to the first group it finds,
    // so a label such as "Testing" would end up on production packages too.
    public static string PackagesProps(IEnumerable<(PackageId Id, string Version)> testPackages) => $"""
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
          </PropertyGroup>

          <ItemGroup>
        {Lines(testPackages.Select(p => $"""    <PackageVersion Include="{p.Id}" Version="{p.Version}" />"""))}
          </ItemGroup>
        </Project>

        """;

    public static string TestsBuildProps(IEnumerable<PackageId> testPackages) => $"""
        <Project>
          <!-- Nested props stop MSBuild's upward search: import the root file explicitly -->
          <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />

          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <IsPackable>false</IsPackable>
            <IsTestProject>true</IsTestProject>
          </PropertyGroup>

          <ItemGroup>
        {Lines(testPackages.Select(id => $"""    <PackageReference Include="{id}" />"""))}
          </ItemGroup>

          <ItemGroup>
            <Using Include="Xunit" />
          </ItemGroup>
        </Project>

        """;

    public static string GlobalJson(SdkVersion sdk) => $$"""
        {
          "sdk": {
            "version": "{{sdk}}",
            "rollForward": "latestFeature"
          },
          "test": {
            "runner": "Microsoft.Testing.Platform"
          }
        }

        """;

    public static string Readme(string solutionName) => $"""
        # {solutionName}

        """;

    private static string Lines(IEnumerable<string> lines) => string.Join('\n', lines);
}
