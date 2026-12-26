using System.Diagnostics;
using System.Reflection;

namespace Ztrata.Packaging.Tests;

/// <summary>Packs the projects once, and runs <c>dotnet</c> in a temporary folder that uses those packages.</summary>
public sealed class PackagesFixture : IAsyncLifetime
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    public string Folder { get; } = Directory.CreateTempSubdirectory("ztrata-").FullName;

    /// <summary>The version of the packages under test.</summary>
    public string Version { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        // Only the packed packages can provide Ztrata, even once the same version is on nuget.org.
        await File.WriteAllTextAsync(Path.Combine(Folder, "NuGet.config"),
            """
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="packages" />
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
              <packageSourceMapping>
                <packageSource key="local"><package pattern="Ztrata*" /></packageSource>
                <packageSource key="nuget.org"><package pattern="*" /></packageSource>
              </packageSourceMapping>
            </configuration>
            """);

        var packages = Path.Combine(Folder, "packages");
        var solution = Path.Combine(GetMetadata("RepositoryRoot"), "Ztrata.slnx");
        await RunAsync("dotnet", "pack", solution, "--no-build", "-c", GetMetadata("Configuration"), "-o", packages);

        const string prefix = "Ztrata.Templates.";
        var template = Assert.Single(Directory.GetFiles(packages, prefix + "*.nupkg"));
        Version = Path.GetFileNameWithoutExtension(template)[prefix.Length..];
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            Directory.Delete(Folder, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Windows can hold on to a program's files for a moment after it exits. The folder is only temporary.
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>Runs a program to completion and returns its output. Fails if the program does.</summary>
    public Task<string> RunAsync(string program, params string[] arguments) => RunInAsync(Folder, program, arguments);

    /// <summary>Does the same in another folder.</summary>
    public async Task<string> RunInAsync(string folder, string program, params string[] arguments)
    {
        var (exitCode, text) = await RunToEndAsync(folder, program, arguments);
        Assert.True(exitCode == 0, $"'{program} {string.Join(' ', arguments)}' failed:\n{text}");
        return text;
    }

    /// <summary>Runs a program that should fail, and returns its output.</summary>
    public async Task<string> FailInAsync(string folder, string program, params string[] arguments)
    {
        var (exitCode, text) = await RunToEndAsync(folder, program, arguments);
        Assert.True(exitCode != 0, $"'{program} {string.Join(' ', arguments)}' should have failed:\n{text}");
        return text;
    }

    private async Task<(int ExitCode, string Text)> RunToEndAsync(string folder, string program, string[] arguments)
    {
        using var process = StartIn(folder, program, arguments);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            return (process.ExitCode, await output + await error);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    /// <summary>Runs npm, which is a script on Windows and so can't be started directly.</summary>
    public Task<string> RunNpmAsync(string folder, params string[] arguments) => OperatingSystem.IsWindows()
        ? RunInAsync(folder, "cmd", ["/c", "npm", .. arguments])
        : RunInAsync(folder, "npm", arguments);

    public Process Start(string program, params string[] arguments) => StartIn(Folder, program, arguments);

    /// <summary>Does the same in another folder.</summary>
    public Process StartIn(string folder, string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // Keeps these packages out of the normal NuGet cache.
        start.Environment["NUGET_PACKAGES"] = Path.Combine(Folder, "cache");

        // Keeps the templates that the CLI installs out of the user's home folder.
        start.Environment["DOTNET_CLI_HOME"] = Path.Combine(Folder, "home");
        start.Environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";

        // Background build servers would keep the output streams open after the command has finished.
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["UseSharedCompilation"] = "false";

        // Set by "dotnet test", and could point the command at the wrong SDK.
        start.Environment.Remove("MSBuildSDKsPath");
        start.Environment.Remove("MSBuildExtensionsPath");

        return Process.Start(start)!;
    }

    private static string GetMetadata(string key) => typeof(PackagesFixture).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == key).Value!;
}
