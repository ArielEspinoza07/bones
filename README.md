# bones

[![CI](https://github.com/ArielEspinoza07/bones/actions/workflows/ci.yml/badge.svg)](https://github.com/ArielEspinoza07/bones/actions/workflows/ci.yml)
[![NuGet Version](https://img.shields.io/nuget/v/ArielEspinoza.Bones)](https://www.nuget.org/packages/ArielEspinoza.Bones)
[![NuGet Downloads](https://img.shields.io/nuget/dt/ArielEspinoza.Bones)](https://www.nuget.org/packages/ArielEspinoza.Bones)
[![License](https://img.shields.io/github/license/ArielEspinoza07/bones)](https://github.com/ArielEspinoza07/bones/blob/main/LICENSE)

A .NET global tool that scaffolds the skeleton of .NET repositories — single- or multi-package — following the
conventions most .NET libraries use: `src/` + `tests/`, one test project per package, central package management
and shared build settings.

## Install

```bash
dotnet tool install --global ArielEspinoza.Bones
```

Requires the .NET 10 SDK or later. Versions up to 0.1.0 were published as `Bones.Cli`; uninstall it first with
`dotnet tool uninstall --global Bones.Cli`.

To build and install it from source:

```bash
git clone https://github.com/ArielEspinoza07/bones.git
cd bones
dotnet pack src/Bones.Cli -c Release -o artifacts
dotnet tool install --global ArielEspinoza.Bones --add-source ./artifacts
```

## Usage

```bash
mkdir acme && cd acme

bones init Acme
bones add project Acme.Billing.Abstractions --no-tests
bones add project Acme.Billing
bones add reference Acme.Billing Acme.Billing.Abstractions
bones add package Serilog -p Acme.Billing
bones add package NSubstitute -p Acme.Billing.Tests

dotnet build
dotnet test
```

Until the first test is written, `dotnet test` exits with code 8 ("zero tests ran"). That is the
[Microsoft.Testing.Platform](https://aka.ms/testingplatform/exitcodes) default and is left on purpose, so an empty
test project is noticed in CI.

| Command | What it does |
|---|---|
| `bones init <name> [--author <name>] [--license mit\|none] [--force]` | Creates the repository structure, the solution and, unless the directory is already in one, a git repository on branch `main`. The package author comes from `--author` or `git config user.name`; `--license` defaults to `mit` (a `LICENSE` file and `PackageLicenseExpression`), `none` writes neither. Keeps existing files unless `--force` is passed; refuses to run if a solution already exists. |
| `bones add project <name> [--no-tests]` | Creates `src/<name>` and `tests/<name>.Tests`, and adds both to the solution. `--no-tests` skips the test project, e.g. for abstractions-only packages. |
| `bones add tests <name>` | Creates the test project for an existing project created with `--no-tests`. Also works in repositories not created by bones, as long as `tests/Directory.Build.props` provides the test framework. |
| `bones add test-framework` | For repositories not created by bones: writes `tests/Directory.Build.props` (xunit.v3 on Microsoft.Testing.Platform), pins the test package versions in `Directory.Packages.props` and sets the test runner in `global.json`. Requires central package management and refuses to run when `tests/` already has projects, since the shared settings would change their framework. |
| `bones add reference <from> <to>` | Adds a project reference between two projects in `src/`. |
| `bones add package <id> -p <project> [--version <v>] [--force]` | Adds a NuGet package. `-p Acme.Billing` targets `src/`, `-p Acme.Billing.Tests` targets `tests/`. Without `--version` it uses the version already pinned in `Directory.Packages.props`, or the latest stable one. A different `--version` than the pinned one would change it for every project, so bones refuses unless you pass `--force`. |

Run `bones <command> --help` for details.

## What gets generated

```
acme/
├─ Acme.slnx
├─ global.json                # installed SDK + Microsoft.Testing.Platform runner
├─ Directory.Build.props      # target framework (latest LTS), nullable, analyzers, warnings as errors
├─ Directory.Packages.props   # central package management: every version lives here
├─ .gitignore, .editorconfig  # from the SDK templates; underscores allowed in test names
├─ .gitattributes             # LF line endings on every OS
├─ LICENSE                    # MIT, unless --license none
├─ README.md                  # included in every package
├─ .github/
│  ├─ dependabot.yml          # keeps actions, NuGet packages and the SDK up to date
│  └─ workflows/
│     ├─ ci.yml               # build, format check and tests on every push and PR
│     └─ publish.yml          # on a v* tag: pack, push to GitHub Packages and nuget.org, create a release
├─ src/
│  ├─ Directory.Build.props   # package metadata (project URL from the git remote), SourceLink, symbols, XML docs, InternalsVisibleTo the tests
│  └─ Acme.Billing/
│     └─ Acme.Billing.csproj
└─ tests/
   ├─ Directory.Build.props   # imports the root props, adds xunit.v3 and code coverage
   └─ Acme.Billing.Tests/
      └─ Acme.Billing.Tests.csproj
```

Nothing is pinned inside bones: the target framework is the latest LTS release the installed SDK builds (SDK 10
and 11 both target `net10.0`, so applications on the LTS runtime can use the packages), test package versions are
resolved from your configured NuGet sources (including private feeds in `nuget.config`), and GitHub Actions are
resolved to their latest major tag when you run `bones init`. `init` therefore needs network access and `git`.

### Publishing a generated repository

`publish.yml` runs when you push a tag such as `v1.2.0`; the tag becomes the package version. Set it up once:

1. On nuget.org, add a [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) policy
   for the repository and the workflow file `publish.yml`.
2. In GitHub, add the repository variable `NUGET_USER` with your nuget.org username
   (Settings → Secrets and variables → Actions → Variables).

To add release notes, write them in an annotated tag; they appear at the top of the GitHub release, above the
notes GitHub generates. `--cleanup=verbatim` keeps Markdown headings, which git would otherwise drop as comments:

```bash
git tag -a v1.2.0 --cleanup=verbatim -F release-notes.md
git push origin v1.2.0
```

A lightweight tag (`git tag v1.2.0`) publishes with the generated notes only.

Project files stay minimal — shared settings and test packages live in the `Directory.*.props` files, so a new
test project is just a `ProjectReference`.

## Development

```bash
dotnet build
dotnet test                                              # all tests, including end-to-end
dotnet test -- --filter-not-trait "Category=EndToEnd"    # fast tests only (no SDK runs, no network)
```

End-to-end tests run bones against the real SDK in a temporary directory and require NuGet and GitHub access.

Releases use the same workflows bones generates: pushing a tag such as `v0.1.0` builds, tests and publishes that
version to GitHub Packages and nuget.org, then creates a GitHub release.

The code follows a light clean architecture inside a single project:

| Folder | Responsibility |
|---|---|
| `Domain/` | Value objects and repository conventions. No I/O. |
| `Application/` | Use cases. Talk to the SDK, git and GitHub only through `IDotnetCli`, `IGit` and `IGitHubActions`. |
| `Infrastructure/` | `DotnetCli`, `Git` and `GitHubActions`, the process- and HTTP-based adapters. |
| `Cli/` | Command definitions, dependency injection and error reporting. |

## License

[MIT](https://github.com/ArielEspinoza07/bones/blob/main/LICENSE)
