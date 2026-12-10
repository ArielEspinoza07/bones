using System.CommandLine;

var rootCommand = new RootCommand("bones — esqueleto de repositorios .NET");

return await rootCommand.Parse(args).InvokeAsync();
