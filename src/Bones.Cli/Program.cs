using Bones.Cli.Cli;

using Microsoft.Extensions.DependencyInjection;

await using var services = new ServiceCollection()
    .AddBones(Directory.GetCurrentDirectory())
    .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

return await BonesCli.RunAsync(args, services, Console.Out, Console.Error);
