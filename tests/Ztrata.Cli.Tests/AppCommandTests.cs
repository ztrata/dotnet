using System.Diagnostics;

namespace Ztrata.Cli.Tests;

/// <summary>Builds a small app once, and runs commands inside it.</summary>
public sealed class CommandApp : IAsyncLifetime
{
    // Such as net10.0, which is also the name of the folder these tests were built to.
    public static readonly string Framework = $"net{Environment.Version.Major}.0";

    private readonly CliFixture _cli = new();

    public string Folder => _cli.Folder;

    public async ValueTask InitializeAsync()
    {
        await WriteAsync("my-app.csproj", GetProject());
        await WriteAsync("Program.cs",
            """
            using Ztrata.Commands;

            var builder = WebApplication.CreateBuilder(args);
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddHostedService<Early>();
            builder.Services.AddSingleton<IAppCommand, Echo>();
            builder.AddZtrata();
            builder.Services.AddHostedService<Early>();
            var app = builder.Build();
            app.UseZtrata();
            Console.WriteLine($"Program.cs is done on .NET {Environment.Version.Major}");
            app.Run();
            Console.WriteLine("The app ran");

            public class Echo : IAppCommand
            {
                public string Name => "echo";
                public Task<int> RunAsync(AppCommandContext context, CancellationToken token)
                {
                    Console.WriteLine(string.Join("|", context.Arguments));
                    return Task.FromResult(3);
                }
            }

            public class Early : IHostedLifecycleService
            {
                public Early() => Console.WriteLine("HOSTED SERVICE");
                public Task StartingAsync(CancellationToken token) => Task.CompletedTask;
                public Task StartAsync(CancellationToken token) => Task.CompletedTask;
                public Task StartedAsync(CancellationToken token) => Task.CompletedTask;
                public Task StoppingAsync(CancellationToken token) => Task.CompletedTask;
                public Task StopAsync(CancellationToken token) => Task.CompletedTask;
                public Task StoppedAsync(CancellationToken token) => Task.CompletedTask;
            }
            """);
        await WriteAsync("Seeders.cs",
            """
            using Ztrata.Data.Seeding;
            using Ztrata.Queues;

            public record LoudJob : IShouldQueue
            {
                public Task HandleAsync() { Console.WriteLine("JOB"); return Task.CompletedTask; }
            }

            public class JobSeeder(IQueue queue) : IDatabaseSeeder
            {
                public async Task SeedAsync(CancellationToken token)
                {
                    await new LoudJob().DispatchAsync(queue);
                    await Task.Delay(200, token);
                }
            }

            [SeedOrder(1)]
            public class BrokenSeeder : IDatabaseSeeder
            {
                public Task SeedAsync() => throw new InvalidOperationException("Out of seeds");
            }
            """);
    }

    public ValueTask DisposeAsync()
    {
        _cli.Dispose();
        return ValueTask.CompletedTask;
    }

    private Task WriteAsync(string path, string content) =>
        File.WriteAllTextAsync(Path.Combine(Folder, path), content, TestContext.Current.CancellationToken);

    /// <summary>Refers to packages that are already built, since building them again could clash with other tests.</summary>
    private static string GetProject()
    {
        // Such as tests/Ztrata.Cli.Tests/bin/Release/net10.0.
        var output = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        var configuration = output.Parent!.Name;
        var tests = output.Parent.Parent!.Parent!.Parent!.FullName;
        var folder = Path.Combine(tests, "Ztrata.Data.Tests", "bin", configuration, "$(TargetFramework)");
        var generator = Path.Combine(tests, "..", "src", "Ztrata.Generator", "bin", configuration, "netstandard2.0", "Ztrata.Generator.dll");
        string[] files = ["Ztrata", "Ztrata.Abstractions", "Ztrata.Data", "Ztrata.Data.Seeding", "Bogus", "Microsoft.EntityFrameworkCore", "Microsoft.EntityFrameworkCore.Abstractions"];
        var references = string.Concat(files.Select(file =>
            $"""<Reference Include="{file}"><HintPath>{Path.Combine(folder, file)}.dll</HintPath></Reference>"""));
        return $"""
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <PropertyGroup><TargetFrameworks>net10.0;net11.0</TargetFrameworks><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
              <ItemGroup>{references}<Analyzer Include="{generator}" /></ItemGroup>
            </Project>
            """;
    }
}

public sealed class AppCommandTests(CommandApp app) : IClassFixture<CommandApp>
{
    // The app has no launchSettings.json, so it runs in Production.
    [Fact]
    public async Task Only_The_Command_Runs()
    {
        var (exitCode, output, error) = await SeedAsync("JobSeeder", "--force", "--framework", CommandApp.Framework);

        Assert.Equal((0, ""), (exitCode, error));
        Assert.Equal([$"Program.cs is done on .NET {Environment.Version.Major}", "Seeded JobSeeder"], output.Trim().ReplaceLineEndings("\n").Split('\n'));
    }

    [Fact]
    public async Task Failures_Are_Reported()
    {
        var (exitCode, _, error) = await SeedAsync("--force", "--framework", CommandApp.Framework);

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Could not seed the database.", error);
        Assert.Contains("Seeded JobSeeder", error);
        Assert.Contains("Out of seeds", error);
        Assert.DoesNotContain("HOSTED SERVICE", error);
    }

    [Fact]
    public async Task Production_Needs_Force()
    {
        var (exitCode, _, error) = await SeedAsync("--framework", CommandApp.Framework);

        Assert.Equal(1, exitCode);
        Assert.Contains("Use --force to seed its database anyway.", error);
        Assert.DoesNotContain("Seeded", error);
    }

    [Fact]
    public async Task The_Latest_Framework_Is_The_Default()
    {
        var (exitCode, output, error) = await SeedAsync("JobSeeder", "--force");

        Assert.Equal((0, ""), (exitCode, error));
        Assert.Contains("Program.cs is done on .NET 11", output);
    }

    [Fact]
    public async Task An_Unknown_Framework_Is_An_Error()
    {
        var (exitCode, _, error) = await SeedAsync("--framework", "net8.0");

        Assert.Equal(1, exitCode);
        Assert.Contains("doesn't target 'net8.0'. Choose from: net10.0, net11.0.", error);
    }

    [Fact]
    public async Task The_App_Runs_Commands_Without_The_Tool()
    {
        var (exitCode, output, _) = await StartAsync(("ZTRATA_COMMAND", "echo"), ("ZTRATA_COMMAND_ARGUMENTS", """["a b","\"c\""]"""));

        Assert.Equal(3, exitCode);
        Assert.Contains("a b|\"c\"", output);
        Assert.DoesNotContain("HOSTED SERVICE", output);
    }

    [Theory]
    [InlineData("ZTRATA_COMMAND", "missing", "The app can't run 'missing'")]
    [InlineData("ZTRATA_SEED", "*", "The 'ztrata' tool is too old")]
    public async Task The_App_Never_Starts_If_It_Cannot_Handle_A_Request(string variable, string value, string expected)
    {
        var (exitCode, output, error) = await StartAsync((variable, value));

        Assert.NotEqual(0, exitCode);
        Assert.Contains(expected, error);
        Assert.DoesNotContain("HOSTED SERVICE", output);
    }

    private Task<(int ExitCode, string Output, string Error)> SeedAsync(params string[] arguments) =>
        CliFixture.RunInAsync(app.Folder, ["db:seed", .. arguments]);

    /// <summary>Builds the app and starts it directly, as a published one would be.</summary>
    private async Task<(int ExitCode, string Output, string Error)> StartAsync(params (string Name, string Value)[] variables)
    {
        var (exitCode, output, _) = await RunAsync(["build", "-nologo", "--framework", CommandApp.Framework], []);
        Assert.True(exitCode == 0, output);
        return await RunAsync([Path.Combine("bin", "Debug", CommandApp.Framework, "my-app.dll")], variables);
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string[] arguments, (string Name, string Value)[] variables)
    {
        var start = new ProcessStartInfo("dotnet", arguments)
        {
            WorkingDirectory = app.Folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var (name, value) in variables)
        {
            start.Environment[name] = value;
        }

        // An app that starts its server would never finish.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        using var process = Process.Start(start)!;
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await output, await error);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
