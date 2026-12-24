using System.Security;

using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <summary>
/// Contents of the files bones writes. Nothing version-specific lives here: the target framework is the latest LTS
/// release the installed SDK builds, and package versions are resolved from NuGet when the repository is initialized.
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
            <LangVersion>latest</LangVersion>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <AnalysisLevel>latest-recommended</AnalysisLevel>
            <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
          </PropertyGroup>
        </Project>

        """;

    /// <summary>Package settings for the projects in src/; tests/ has its own file.</summary>
    /// <param name="author">The package author, or <c>null</c> to leave it out.</param>
    public static string SrcBuildProps(string? author, PackageLicense license)
    {
        var metadata = new List<string>();
        if (author is not null)
            metadata.Add($"    <Authors>{SecurityElement.Escape(author)}</Authors>");
        if (license == PackageLicense.Mit)
            metadata.Add("    <PackageLicenseExpression>MIT</PackageLicenseExpression>");
        metadata.Add("    <PackageReadmeFile>README.md</PackageReadmeFile>");

        return $"""
            <Project>
              <!-- Nested props stop MSBuild's upward search: import the root file explicitly -->
              <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />

              <!-- Settings of every package. The version comes from the v* tag (see .github/workflows/publish.yml). -->
              <PropertyGroup>
            {Lines(metadata)}

                <!-- SourceLink: the repository URL comes from the git remote when the package is built -->
                <PublishRepositoryUrl>true</PublishRepositoryUrl>
                <EmbedUntrackedSources>true</EmbedUntrackedSources>

                <!-- Symbol packages (.snupkg) and XML documentation for IntelliSense -->
                <IncludeSymbols>true</IncludeSymbols>
                <SymbolPackageFormat>snupkg</SymbolPackageFormat>
                <GenerateDocumentationFile>true</GenerateDocumentationFile>
              </PropertyGroup>

              <!-- The project URL defaults to the repository URL that SourceLink reads from the git remote -->
              <Target Name="SetPackageProjectUrlFromRepository"
                      AfterTargets="InitializeSourceControlInformation"
                      Condition="'$(PackageProjectUrl)' == '' and '$(ScmRepositoryUrl)' != ''">
                <PropertyGroup>
                  <PackageProjectUrl>$([System.Text.RegularExpressions.Regex]::Replace('$(ScmRepositoryUrl)', '\.git$', ''))</PackageProjectUrl>
                </PropertyGroup>
              </Target>

              <ItemGroup>
                <None Include="$(MSBuildThisFileDirectory)..\README.md" Pack="true" PackagePath="\" />
                <!-- Each package is tested by its own <Package>.Tests project -->
                <InternalsVisibleTo Include="$(AssemblyName).Tests" />
              </ItemGroup>
            </Project>

            """;
    }

    /// <summary>LF everywhere, in the repository and the working copy, for consistent diffs across OSes.</summary>
    public const string GitAttributes = """
        # Normalize line endings to LF everywhere (repository and working copy) for consistent diffs across OSes.
        * text=auto eol=lf

        """;

    /// <summary>Rules appended to the SDK's .editorconfig template.</summary>
    public const string EditorConfigTestRules = """

        # Allow underscores (_) in test method names (e.g. Method_Should_When)
        [tests/**/*.cs]
        dotnet_diagnostic.CA1707.severity = none

        """;

    public static string MitLicense(int year, string holder) => $"""
        MIT License

        Copyright (c) {year} {holder}

        Permission is hereby granted, free of charge, to any person obtaining a copy
        of this software and associated documentation files (the "Software"), to deal
        in the Software without restriction, including without limitation the rights
        to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
        copies of the Software, and to permit persons to whom the Software is
        furnished to do so, subject to the following conditions:

        The above copyright notice and this permission notice shall be included in all
        copies or substantial portions of the Software.

        THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
        IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
        FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
        AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
        LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
        OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
        SOFTWARE.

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

    /// <summary>Test runner xunit.v3 requires with the .NET 10+ SDK; set in global.json.</summary>
    public const string TestingPlatformRunner = "Microsoft.Testing.Platform";

    public static string GlobalJson(SdkVersion sdk) => $$"""
        {
          "sdk": {
            "version": "{{sdk}}",
            "rollForward": "latestFeature"
          },
          "test": {
            "runner": "{{TestingPlatformRunner}}"
          }
        }

        """;

    public static string Readme(string solutionName) => $"""
        # {solutionName}

        """;

    public const string CheckoutAction = "actions/checkout";
    public const string SetupDotnetAction = "actions/setup-dotnet";
    public const string NuGetLoginAction = "NuGet/login";
    public const string ReleaseAction = "softprops/action-gh-release";

    /// <summary>Every action the generated workflows use, resolved to its latest major tag at init.</summary>
    public static readonly IReadOnlyList<string> WorkflowActions =
        [CheckoutAction, SetupDotnetAction, NuGetLoginAction, ReleaseAction];

    public static string CiWorkflow(IReadOnlyDictionary<string, string> actionVersions) => $$$"""
        name: CI

        on:
          push:
            branches: [main]
          pull_request:
            branches: [main]

        permissions:
          contents: read

        jobs:
          format:
            runs-on: ubuntu-latest

            steps:
              - name: Checkout repository
                uses: {{{Uses(CheckoutAction, actionVersions)}}}

              - name: Setup .NET
                uses: {{{Uses(SetupDotnetAction, actionVersions)}}}
                with:
                  global-json-file: global.json

              - name: Restore dependencies
                run: dotnet restore

              - name: Check code formatting
                run: dotnet format --verify-no-changes --no-restore

          test:
            runs-on: ubuntu-latest

            steps:
              - name: Checkout repository
                uses: {{{Uses(CheckoutAction, actionVersions)}}}

              - name: Setup .NET
                uses: {{{Uses(SetupDotnetAction, actionVersions)}}}
                with:
                  global-json-file: global.json

              - name: Restore dependencies
                run: dotnet restore

              - name: Build
                run: dotnet build --configuration Release --no-restore

              - name: Run tests
                run: dotnet test --configuration Release --no-build

        """;

    public static string PublishWorkflow(IReadOnlyDictionary<string, string> actionVersions) => $$$"""
        # Publishes every packable project when a version tag (v1.2.3) is pushed.
        # Setup once per repository:
        #   - nuget.org: add a Trusted Publishing policy for this repository and the workflow file 'publish.yml'.
        #   - GitHub: Settings > Secrets and variables > Actions > Variables: NUGET_USER = your nuget.org username.
        # Release notes: the message of an annotated tag becomes the top of the GitHub release, above the generated
        # notes. Keep Markdown headings with --cleanup=verbatim, otherwise git drops lines starting with '#':
        #   git tag -a v1.2.3 --cleanup=verbatim -F release-notes.md
        name: Publish

        on:
          push:
            tags:
              - 'v*'

        permissions:
          contents: write
          packages: write
          id-token: write

        jobs:
          publish:
            runs-on: ubuntu-latest

            steps:
              - name: Checkout repository
                uses: {{{Uses(CheckoutAction, actionVersions)}}}

              - name: Setup .NET
                uses: {{{Uses(SetupDotnetAction, actionVersions)}}}
                with:
                  global-json-file: global.json

              - name: Extract version from tag
                id: get_version
                run: echo "VERSION=${GITHUB_REF_NAME#v}" >> "$GITHUB_OUTPUT"

              - name: Restore dependencies
                run: dotnet restore

              - name: Build
                run: dotnet build --configuration Release --no-restore -p:Version=${{ steps.get_version.outputs.VERSION }}

              - name: Run tests
                run: dotnet test --configuration Release --no-build

              - name: Pack NuGet packages
                run: dotnet pack --configuration Release --no-build --output ./nupkgs -p:Version=${{ steps.get_version.outputs.VERSION }}

              - name: Publish to GitHub Packages
                run: dotnet nuget push "./nupkgs/*.nupkg" --source "https://nuget.pkg.github.com/${{ github.repository_owner }}/index.json" --api-key ${{ secrets.GITHUB_TOKEN }} --skip-duplicate

              - name: NuGet login (Trusted Publishing)
                id: nuget-login
                uses: {{{Uses(NuGetLoginAction, actionVersions)}}}
                with:
                  user: ${{ vars.NUGET_USER }}

              - name: Publish to NuGet.org
                run: dotnet nuget push "./nupkgs/*.nupkg" --source https://api.nuget.org/v3/index.json --api-key ${{ steps.nuget-login.outputs.NUGET_API_KEY }} --skip-duplicate

              - name: Read release notes from the tag
                run: |
                  # actions/checkout recreates the tag without its annotation; fetch the tag object itself.
                  git fetch --force --depth=1 origin "refs/tags/$GITHUB_REF_NAME:refs/tags/$GITHUB_REF_NAME"
                  # Annotated tags carry the notes; a lightweight tag would return the commit message instead.
                  if [ "$(git cat-file -t "$GITHUB_REF_NAME")" = "tag" ]; then
                    git tag -l --format='%(contents)' "$GITHUB_REF_NAME" > release-notes.md
                  else
                    : > release-notes.md
                  fi

              - name: Create GitHub release
                uses: {{{Uses(ReleaseAction, actionVersions)}}}
                with:
                  body_path: release-notes.md
                  generate_release_notes: true
                  files: |
                    ./nupkgs/*.nupkg
                    ./nupkgs/*.snupkg

        """;

    /// <summary>
    /// Keeps actions, NuGet packages and the pinned SDK current after the repository is generated.
    /// Updates are grouped per ecosystem: with central package management, separate NuGet PRs edit adjacent
    /// lines of Directory.Packages.props and conflict with each other.
    /// </summary>
    public const string Dependabot = """
        version: 2
        updates:
          - package-ecosystem: github-actions
            directory: /
            schedule:
              interval: weekly
            commit-message:
              prefix: ci
              include: scope
            groups:
              github-actions:
                patterns:
                  - "*"

          - package-ecosystem: nuget
            directory: /
            schedule:
              interval: weekly
            commit-message:
              prefix: build
              include: scope
            # These packages follow the target framework: major versions are taken when the TFM changes.
            ignore:
              - dependency-name: "Microsoft.Extensions.*"
                update-types: ["version-update:semver-major"]
              - dependency-name: "Microsoft.AspNetCore.*"
                update-types: ["version-update:semver-major"]
            groups:
              nuget:
                patterns:
                  - "*"

          - package-ecosystem: dotnet-sdk
            directory: /
            schedule:
              interval: weekly
            commit-message:
              prefix: build
              include: scope

        """;

    private static string Uses(string action, IReadOnlyDictionary<string, string> actionVersions) =>
        $"{action}@{actionVersions[action]}";

    private static string Lines(IEnumerable<string> lines) => string.Join('\n', lines);
}
