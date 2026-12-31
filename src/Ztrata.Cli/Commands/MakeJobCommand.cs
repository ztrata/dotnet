using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

internal sealed class MakeJobCommand(string directory)
    : MakeCommand("make:job", "Add a background job", "name", "The class name, such as SendWelcomeEmail", directory)
{
    protected override IReadOnlyList<SourceFile> CreateFiles(string name, ParseResult result) =>
        [ClassFile.Create("Jobs", name, static (@namespace, className) =>
            $$"""
            using Ztrata.Queues;

            namespace {{@namespace}};

            public record {{className}}() : IShouldQueue
            {
                public Task HandleAsync(CancellationToken cancellationToken)
                {
                    return Task.CompletedTask;
                }
            }
            """)];
}
