using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

internal sealed class MakeServiceCommand : MakeCommand
{
    private readonly Option<bool> _singleton = new("--singleton") { Description = "Share one instance across the app" };
    private readonly Option<bool> _transient = new("--transient") { Description = "Create an instance each time it is injected" };

    public MakeServiceCommand(string directory)
        : base("make:service", "Add a service, scoped by default", "name", "The class name, such as UserRepository", directory)
    {
        Add(_singleton);
        Add(_transient);
    }

    protected override IReadOnlyList<SourceFile> CreateFiles(string name, ParseResult result)
    {
        var lifetime = (result.GetValue(_singleton), result.GetValue(_transient)) switch
        {
            (true, true) => throw new CliException("Use either --singleton or --transient, not both."),
            (true, _) => "Singleton",
            (_, true) => "Transient",
            _ => "Scoped",
        };
        return [ClassFile.Create("Services", name, (@namespace, className) =>
            $$"""
            using Ztrata.DependencyInjection;

            namespace {{@namespace}};

            [{{lifetime}}]
            public class {{className}}
            {
            }
            """)];
    }
}
