using System.CommandLine;

var rootCommand = new RootCommand("bones — scaffolding for .NET repositories");

return await rootCommand.Parse(args).InvokeAsync();
