using System.CommandLine;
using Ztrata.Cli.Commands;

namespace Ztrata.Cli.Tests;

public class RootCommandTests
{
    [Fact]
    public void Help_Prints_The_Description()
    {
        var output = new StringWriter();

        var exitCode = new ZRootCommand()
            .Parse("--help")
            .Invoke(new InvocationConfiguration { Output = output });

        Assert.Equal(0, exitCode);
        Assert.Contains("Ztrata CLI", output.ToString());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("two")]
    public async Task Rollback_Checks_The_Step_Before_Building(string step)
    {
        using var fixture = new CliFixture();

        var (exitCode, _, error) = await fixture.RunAsync("migrate:rollback", "--step", step);

        Assert.Equal(1, exitCode);
        Assert.Contains("--step", error);
        Assert.False(Directory.Exists(Path.Combine(fixture.Folder, "obj")));
    }

    [Fact]
    public async Task New_Needs_A_Known_Inertia_Framework()
    {
        var folder = Directory.CreateTempSubdirectory("ztrata-").FullName;
        try
        {
            var (exitCode, _, error) = await CliFixture.RunInAsync(folder, ["new", "MyApp", "--inertia", "angular"]);

            Assert.Equal(1, exitCode);
            Assert.Contains("angular", error);
            Assert.Empty(Directory.GetFileSystemEntries(folder));
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public async Task New_Auth_Requires_Inertia()
    {
        using var fixture = new CliFixture();
        var (exitCode, _, error) = await fixture.RunAsync(["new", "MyApp", "--auth"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("--auth requires --inertia", error);
        Assert.False(Directory.Exists(Path.Combine(fixture.Folder, "MyApp")));
    }
}
