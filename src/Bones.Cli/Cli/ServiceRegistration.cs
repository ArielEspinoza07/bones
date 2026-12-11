using Bones.Cli.Application;
using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;
using Bones.Cli.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

namespace Bones.Cli.Cli;

public static class ServiceRegistration
{
    /// <param name="repositoryRoot">Absolute path of the repository bones operates on.</param>
    public static IServiceCollection AddBones(this IServiceCollection services, string repositoryRoot) =>
        services
            .AddSingleton(new RepositoryLayout(repositoryRoot))
            .AddSingleton<RepositoryState>()
            .AddSingleton<ProcessRunner>()
            .AddSingleton<IDotnetCli, DotnetCli>()
            .AddSingleton<IGitHubActions, GitHubActions>()
            .AddSingleton<IGit, Git>()
            .AddSingleton(TimeProvider.System)
            .AddTransient<InitRepository>()
            .AddTransient<AddProject>()
            .AddTransient<AddTests>()
            .AddTransient<AddTestFramework>()
            .AddTransient<AddReference>()
            .AddTransient<AddPackage>();
}
