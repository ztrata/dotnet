using System.CommandLine;
using Ztrata.Cli.Commands;

namespace Ztrata.Cli.Tests;

public class RootCommandTests
{
    [Fact]
    public void Help_Prints_The_Description()
    {
        var output = new StringWriter();

        var exitCode = new ZtrataRootCommand()
            .Parse("--help")
            .Invoke(new InvocationConfiguration { Output = output });

        Assert.Equal(0, exitCode);
        Assert.Contains("The Ztrata command-line tool.", output.ToString());
    }
}
