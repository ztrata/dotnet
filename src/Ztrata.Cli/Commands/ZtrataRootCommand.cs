using System.CommandLine;

namespace Ztrata.Cli.Commands;

public sealed class ZtrataRootCommand : RootCommand
{
    /// <param name="directory">The folder to work in. Uses the current one if left out.</param>
    public ZtrataRootCommand(string? directory = null) : base("Ztrata CLI")
    {
        directory ??= Directory.GetCurrentDirectory();
        Add(new NewCommand(directory));
        Add(new MakeRouteCommand(directory));
        Add(new MakeServiceCommand(directory));
        Add(new MakeJobCommand(directory));
    }
}
