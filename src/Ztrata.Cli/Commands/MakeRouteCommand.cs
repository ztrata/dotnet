using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

internal sealed class MakeRouteCommand : MakeCommand
{
    // Several values are allowed because PowerShell turns get,post into two arguments.
    private readonly Option<string[]> _methods = new("--methods")
    {
        Description = "The HTTP methods to handle, such as get,post",
        DefaultValueFactory = _ => ["get"],
        AllowMultipleArgumentsPerToken = true,
    };

    public MakeRouteCommand(string directory)
        : base("make:route", "Add a route", "path", "The path in the Routes folder, such as \"Users/[Id]\"", directory) =>
        Add(_methods);

    protected override IReadOnlyList<SourceFile> CreateFiles(string name, ParseResult result) =>
        [RouteFile.Create(name, result.GetRequiredValue(_methods))];
}
