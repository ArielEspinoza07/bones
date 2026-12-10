namespace Bones.Cli.Application;

/// <summary>
/// Contents of the files bones writes. Project files stay minimal: shared settings live in the Directory.*.props files.
/// </summary>
internal static class Templates
{
    // Keep in sync with the versions bones itself is tested with (Directory.Packages.props at the repository root).
    private const string XunitVersion = "4.0.4";
    private const string CodeCoverageVersion = "18.12.0";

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

    public const string BuildProps = """
        <Project>
          <!-- Common settings for every project in the repository -->
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
          </PropertyGroup>
        </Project>

        """;

    public const string PackagesProps = $"""
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
          </PropertyGroup>

          <ItemGroup Label="Testing">
            <PackageVersion Include="xunit.v3" Version="{XunitVersion}" />
            <PackageVersion Include="Microsoft.Testing.Extensions.CodeCoverage" Version="{CodeCoverageVersion}" />
          </ItemGroup>
        </Project>

        """;

    public const string TestsBuildProps = """
        <Project>
          <!-- Nested props stop MSBuild's upward search: import the root file explicitly -->
          <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />

          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <IsPackable>false</IsPackable>
            <IsTestProject>true</IsTestProject>
          </PropertyGroup>

          <ItemGroup>
            <PackageReference Include="xunit.v3" />
            <PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" />
          </ItemGroup>

          <ItemGroup>
            <Using Include="Xunit" />
          </ItemGroup>
        </Project>

        """;

    public static string GlobalJson(string sdkVersion) => $$"""
        {
          "sdk": {
            "version": "{{sdkVersion}}",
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
}
