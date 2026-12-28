using System.CommandLine;
using System.Text.Json;
using Ztrata.Cli.Commands;

namespace Ztrata.Cli.Tests;

/// <summary>Replays what <c>dotnet ef</c> prints, since the tool isn't there everywhere.</summary>
public sealed class MakeMigrationTests : IDisposable
{
    private const string NoChanges = "info:    No changes have been made to the model since the last migration.\n";
    private const string Changes = "error:   Changes have been made to the model since the last migration. Add a new migration.\n";

    private readonly CliFixture _cli = new();
    private readonly List<string> _calls = [];

    public void Dispose() => _cli.Dispose();

    [Fact]
    public async Task Lists_The_Files_And_Shows_Warnings()
    {
        Directory.CreateDirectory(Path.Combine(_cli.Folder, "Migrations"));
        await File.WriteAllTextAsync(GetPath("AppDbModelSnapshot.cs"), "", TestContext.Current.CancellationToken);

        // The second line is from the app's own log.
        var (exitCode, output, error) = await RunAsync(
            ["addPosts"],
            pending: (1, Changes),
            added: (0, "warn:    An operation was scaffolded that may result in the loss of data.\nwarn: Microsoft.Hosting[0]\n" + GetFiles("AddPosts")));

        Assert.Equal((0, ""), (exitCode, error));
        Assert.Equal(
            """
            Created Migrations/1_AddPosts.cs
            Created Migrations/1_AddPosts.Designer.cs
            Updated Migrations/AppDbModelSnapshot.cs
            Warning: An operation was scaffolded that may result in the loss of data.

            """.ReplaceLineEndings("\n"),
            output);
        Assert.Equal(
            ["ef --version", "build", "ef migrations has-pending-model-changes", "ef migrations add AddPosts --json"],
            _calls.Select(static call => call.Replace(" --no-build --no-color --prefix-output", "")));
    }

    [Fact]
    public async Task Nothing_Is_Created_If_The_Models_Have_Not_Changed()
    {
        var (exitCode, output, _) = await RunAsync(["AddPosts"], pending: (0, NoChanges));

        Assert.Equal(0, exitCode);
        Assert.StartsWith("The models haven't changed since the last migration", output);
        Assert.DoesNotContain(_calls, static call => call.StartsWith("ef migrations add", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_Empty_Migration_Can_Be_Asked_For()
    {
        var (exitCode, output, _) = await RunAsync(["FixNames", "--empty"], pending: (0, NoChanges), added: (0, GetFiles("FixNames")));

        Assert.Equal(0, exitCode);
        Assert.StartsWith("Created Migrations/1_FixNames.cs\n", output);
    }

    [Fact]
    public async Task The_Context_And_Framework_Are_Passed_On()
    {
        await RunAsync(["AddPosts", "--context", "AppDb", "--framework", "net10.0"], pending: (1, Changes), added: (0, GetFiles("AddPosts")));

        Assert.Equal("build --framework net10.0", _calls[1]);
        Assert.All(_calls.Skip(2), static call => Assert.Contains("--context AppDb --framework net10.0 --no-build", call));
    }

    [Fact]
    public async Task A_Missing_Tool_Is_Explained_Before_Building()
    {
        var (exitCode, _, error) = await RunAsync(["AddPosts"], version: 1);

        Assert.Equal(1, exitCode);
        Assert.Contains("dotnet tool install --global dotnet-ef", error);
        Assert.Equal(["ef --version"], _calls);
    }

    [Theory]
    [InlineData("Your startup project 'my-app' doesn't reference Microsoft.EntityFrameworkCore.Design.", true)]
    [InlineData("No DbContext named 'Nope' was found.", false)]
    public async Task Problems_Are_Passed_On(string problem, bool isDesignPackage)
    {
        var (exitCode, output, error) = await RunAsync(["AddPosts"], pending: (1, $"error:   {problem}\n"), added: (1, $"error:   {problem}\n"));

        Assert.Equal((1, ""), (exitCode, output));
        Assert.StartsWith($"Could not create the migration.\n{problem}\n", error);
        Assert.Equal(isDesignPackage, error.Contains("dotnet add package Microsoft.EntityFrameworkCore.Design"));
    }

    [Theory]
    [InlineData("add-posts")]
    [InlineData("1Posts")]
    [InlineData("../Posts")]
    [InlineData("AddPosts", "--context", "*")]
    public async Task Invalid_Input_Runs_Nothing(params string[] arguments)
    {
        var (exitCode, _, error) = await RunAsync(arguments);

        Assert.Equal(1, exitCode);
        Assert.NotEmpty(error);
        Assert.Empty(_calls);
    }

    private string GetPath(string file) => Path.Combine(_cli.Folder, "Migrations", file);

    private string GetFiles(string name)
    {
        var json = JsonSerializer.Serialize(
            new
            {
                migrationFile = GetPath($"1_{name}.cs"),
                metadataFile = GetPath($"1_{name}.Designer.cs"),
                snapshotFile = GetPath("AppDbModelSnapshot.cs"),
            },
            new JsonSerializerOptions { WriteIndented = true });
        return string.Concat(json.ReplaceLineEndings("\n").Split('\n').Select(static line => $"data:    {line}\r\n"));
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(
        string[] arguments, int version = 0, (int, string) pending = default, (int, string) added = default)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var command = new MakeMigrationCommand(_cli.Folder, (_, dotnet, _, _) =>
        {
            var call = string.Join(' ', dotnet);
            var (exitCode, text) = call switch
            {
                "ef --version" => (version, ""),
                _ when call.StartsWith("build ", StringComparison.Ordinal) => (0, ""),
                _ when call.StartsWith("ef migrations has-pending-model-changes", StringComparison.Ordinal) => pending,
                _ when call.StartsWith("ef migrations add", StringComparison.Ordinal) => added,
                _ => throw new InvalidOperationException(call),
            };
            _calls.Add(call.StartsWith("build ", StringComparison.Ordinal)
                ? string.Join(' ', dotnet.Where(static (_, index) => index is 0 or > 4))
                : call);
            return Task.FromResult(new DotNetResult(exitCode, text, ""));
        });
        var exitCode = await command.Parse(arguments)
            .InvokeAsync(new InvocationConfiguration { Output = output, Error = error }, TestContext.Current.CancellationToken);
        return (exitCode, output.ToString().ReplaceLineEndings("\n"), error.ToString().ReplaceLineEndings("\n"));
    }
}
