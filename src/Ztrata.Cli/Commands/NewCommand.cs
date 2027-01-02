using System.CommandLine;
using System.Reflection;

namespace Ztrata.Cli.Commands;

internal sealed class NewCommand : ZCommand
{
    /// <summary>The exit code of <c>dotnet new</c> when the template isn't installed.</summary>
    private const int TemplateNotFound = 103;

    private readonly string _directory;
    private readonly Argument<string> _name = new("name") { Description = "The name of the app, such as MyApp" };
    private readonly Option<string?> _inertia = new("--inertia")
    {
        Description = "Add pages, using Inertia and this frontend framework (react if left out)",
        HelpName = "framework",
        Arity = ArgumentArity.ZeroOrOne,
    };
    private readonly Option<bool> _auth = new("--auth") { Description = "Add account pages to a React or Svelte Inertia app" };

    public NewCommand(string directory) : base("new", "Create a new app")
    {
        _directory = directory;
        _inertia.AcceptOnlyFromAmong("react", "vue", "svelte");
        Add(_name);
        Add(_inertia);
        Add(_auth);
    }

    protected override async Task RunAsync(ParseResult result, CancellationToken cancellationToken)
    {
        var name = result.GetRequiredValue(_name);
        if (!IsValid(name))
        {
            throw new CliException(
                $"'{name}' is not a valid app name. Start with a letter, and use only letters, digits, '-', '_' and '.'.");
        }

        if (Path.Exists(Path.Combine(_directory, name)))
        {
            throw new CliException($"'{name}' already exists in this folder.");
        }

        // Without a framework, the template picks its default.
        var hasPages = result.GetResult(_inertia) is not null;
        var framework = result.GetValue(_inertia);
        var hasAuth = result.GetValue(_auth);
        if (hasAuth && (!hasPages || framework is "vue"))
        {
            throw new CliException("--auth requires --inertia with React or Svelte. Use --inertia --auth or --inertia svelte --auth.");
        }

        string[] template = (hasPages, framework) switch
        {
            (false, _) => ["empty"],
            (_, null) => ["pages"],
            (_, { } selected) => ["pages", "--inertia", selected],
        };
        var version = GetVersion();

        // A separate template folder per version keeps the app in step with this tool,
        // without changing the templates the user has installed.
        string[] hive = ["--debug:custom-hive", Path.Combine(GetHome(), ".ztrata", "templates", version)];
        string[] auth = hasAuth ? ["--auth"] : [];
        string[] create = ["new", .. template, .. auth, "-n", name, "--no-update-check", .. hive];

        var created = await DotNet.RunAsync(_directory, create, cancellationToken);
        if (created.ExitCode == TemplateNotFound)
        {
            var installed = await DotNet.RunAsync(
                _directory,
                ["new", "install", $"Ztrata.Templates@{version}", .. hive],
                cancellationToken);
            installed.ThrowIfFailed($"Could not install the Ztrata {version} templates.");
            created = await DotNet.RunAsync(_directory, create, cancellationToken);
        }

        created.ThrowIfFailed($"Could not create '{name}'.");
        await result.InvocationConfiguration.Output.WriteLineAsync(
            $"""
            Created {name}. To start it:

              cd {name}
              {(hasPages ? "npm install\n  dotnet watch" : "dotnet run")}
            """);
    }

    private static bool IsValid(string name) =>
        name.Length > 0
        && char.IsLetter(name[0])
        && name.Split('.').All(static part => part.Length > 0)
        && name.All(static c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.');

    /// <summary>The version of this tool, without the commit that a build may add after a '+'.</summary>
    private static string GetVersion() => typeof(NewCommand).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
        .InformationalVersion.Split('+')[0];

    /// <summary>The folder that <c>dotnet</c> keeps its own user files in.</summary>
    private static string GetHome() => Environment.GetEnvironmentVariable("DOTNET_CLI_HOME") is { Length: > 0 } home
        ? Path.GetFullPath(home)
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
}
