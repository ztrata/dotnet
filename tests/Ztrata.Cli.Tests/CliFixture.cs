using System.CommandLine;
using Ztrata.Cli.Commands;

namespace Ztrata.Cli.Tests;

/// <summary>Runs commands in a temporary folder with an empty project called <c>my-app</c>.</summary>
public sealed class CliFixture : IDisposable
{
    public CliFixture() => File.WriteAllText(
        Path.Combine(Folder, "my-app.csproj"),
        """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""");

    public string Folder { get; } = Directory.CreateTempSubdirectory("ztrata-").FullName;

    public void Dispose() => Directory.Delete(Folder, recursive: true);

    public string Read(string path) => File.ReadAllText(Path.Combine(Folder, path)).ReplaceLineEndings("\n");

    public Task<(int ExitCode, string Output, string Error)> RunAsync(params string[] arguments) => RunInAsync(Folder, arguments);

    public static async Task<(int ExitCode, string Output, string Error)> RunInAsync(string folder, params string[] arguments)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = await new ZtrataRootCommand(folder)
            .Parse(arguments)
            .InvokeAsync(new InvocationConfiguration { Output = output, Error = error }, TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }
}
