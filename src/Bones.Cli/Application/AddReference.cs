using Bones.Cli.Application.Ports;
using Bones.Cli.Domain;

namespace Bones.Cli.Application;

/// <summary>
/// Adds a ProjectReference between two production projects in src/.
/// </summary>
public sealed class AddReference(RepositoryState state, IDotnetCli dotnet)
{
    public async Task ExecuteAsync(ProjectName from, ProjectName to, CancellationToken ct)
    {
        if (from == to)
            throw new BonesException($"Project '{from}' cannot reference itself.");

        var fromProjectFile = state.RequireProjectFile(ProjectTarget.Production(from));
        var toProjectFile = state.RequireProjectFile(ProjectTarget.Production(to));

        await dotnet.AddProjectReferenceAsync(fromProjectFile, toProjectFile, ct);
    }
}
