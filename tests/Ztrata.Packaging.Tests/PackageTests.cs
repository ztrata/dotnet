using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Ztrata.Packaging.Tests;

public class PackageTests(PackagesFixture packages) : IClassFixture<PackagesFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public async Task App_Created_From_The_Empty_Template_Responds(string framework)
    {
        var folder = $"demo-{framework}";
        var output = $"app-{framework}";
        var hive = Path.Combine(packages.Folder, $"hive-{framework}");
        var template = Path.Combine(packages.Folder, "packages", $"Ztrata.Templates.{packages.Version}.nupkg");
        await packages.RunAsync("dotnet", "new", "install", template, "--debug:custom-hive", hive);
        await packages.RunAsync("dotnet", "new", "empty", "-n", "Demo", "-o", folder, "--debug:custom-hive", hive);

        var projectFile = Path.Combine(packages.Folder, folder, "Demo.csproj");
        var project = await File.ReadAllTextAsync(projectFile, Token);
        Assert.Contains($"Include=\"Ztrata\" Version=\"{packages.Version}\"", project);

        const string templateFramework = "<TargetFramework>net10.0</TargetFramework>";
        Assert.Contains(templateFramework, project);
        project = project.Replace(templateFramework, $"<TargetFramework>{framework}</TargetFramework>");
        await File.WriteAllTextAsync(projectFile, project, Token);

        await packages.RunAsync("dotnet", "build", folder, "-o", output);

        // The app must use the package's files for its own framework, not fall back to older ones.
        var dependencies = await File.ReadAllTextAsync(Path.Combine(packages.Folder, output, "Demo.deps.json"), Token);
        Assert.Contains($"lib/{framework}/Ztrata.dll", dependencies);

        using var app = packages.Start("dotnet", Path.Combine(output, "Demo.dll"), "--urls", "http://127.0.0.1:0");
        try
        {
            using var client = new HttpClient { BaseAddress = await ReadAddressAsync(app.StandardOutput) };
            Assert.Equal("Hello from Ztrata", await client.GetStringAsync("/", Token));
        }
        finally
        {
            app.Kill(entireProcessTree: true);
            await app.WaitForExitAsync(Token);
        }
    }

    [Fact]
    public void Every_Package_Has_A_Readme()
    {
        var files = Directory.GetFiles(Path.Combine(packages.Folder, "packages"), "*.nupkg");

        Assert.NotEmpty(files);
        Assert.All(files, static file =>
        {
            using var package = ZipFile.OpenRead(file);
            using var nuspec = Assert.Single(package.Entries, static entry => entry.FullName.EndsWith(".nuspec")).Open();
            var readme = XDocument.Load(nuspec).Descendants().SingleOrDefault(static element => element.Name.LocalName == "readme");

            Assert.Equal("README.md", readme?.Value);
            Assert.True(package.GetEntry("README.md") is { Length: > 0 });
        });
    }

    [Fact]
    public async Task Cli_Installs_As_A_Tool()
    {
        await packages.RunAsync("dotnet", "tool", "install", "Ztrata.Cli", "--version", packages.Version, "--tool-path", "tools");

        var help = await packages.RunAsync(Path.Combine(packages.Folder, "tools", "ztrata"), "--help");

        Assert.Contains("Ztrata CLI", help);
        Assert.Contains("ztrata [command]", help);
    }

    [Fact]
    public async Task Cli_Creates_An_App_That_Builds_And_Responds()
    {
        await packages.RunAsync("dotnet", "tool", "install", "Ztrata.Cli", "--version", packages.Version, "--tool-path", "app-tools");
        var ztrata = Path.Combine(packages.Folder, "app-tools", "ztrata");
        await packages.RunAsync(ztrata, "new", "my-shop");

        var project = Path.Combine(packages.Folder, "my-shop");
        string[][] commands =
        [
            ["make:route", "Users/Index", "--methods", "get,post,put,patch,delete"],
            ["make:route", "Users/[Id]", "--methods", "get,delete"],
            ["make:route", "Users/[Id]/Posts/[Slug]"],
            ["make:route", "Users/[Id]/Index", "--methods", "put"],
            ["make:route", "Tags"],
            ["make:route", "Tags/[Class]"],
            ["make:route", "Home/About"],
            ["make:route", "[Page]", "--methods", "post"],
            ["make:service", "UserRepository"],
            ["make:service", "Clock", "--singleton"],
            ["make:service", "Billing/InvoiceSender", "--transient"],
            ["make:job", "SendWelcomeEmail"],
        ];
        foreach (var command in commands)
        {
            await packages.RunInAsync(project, ztrata, command);
        }

        await packages.RunAsync("dotnet", "build", "my-shop", "-o", "shop", "-warnaserror");

        using var app = packages.Start("dotnet", Path.Combine("shop", "my-shop.dll"), "--urls", "http://127.0.0.1:0");
        try
        {
            using var client = new HttpClient { BaseAddress = await ReadAddressAsync(app.StandardOutput) };
            Assert.Equal("Hello from Ztrata", await client.GetStringAsync("/", Token));
            foreach (var url in new[] { "/users", "/users/1", "/users/1/posts/hello", "/tags", "/tags/new", "/home/about" })
            {
                using var response = await client.GetAsync(url, Token);
                Assert.True(response.IsSuccessStatusCode, $"{url} returned {response.StatusCode}");
            }
        }
        finally
        {
            app.Kill(entireProcessTree: true);
            await app.WaitForExitAsync(Token);
        }
    }

    [Fact]
    public async Task Cli_Seeds_The_Database_Of_An_App()
    {
        await packages.RunAsync("dotnet", "tool", "install", "Ztrata.Cli", "--version", packages.Version, "--tool-path", "seed-tools");
        var ztrata = Path.Combine(packages.Folder, "seed-tools", "ztrata");
        await packages.RunAsync(ztrata, "new", "seeded");

        var project = Path.Combine(packages.Folder, "seeded");
        await packages.RunInAsync(project, "dotnet", "add", "package", "Ztrata.Data.Seeding", "--version", packages.Version);
        await packages.RunInAsync(project, "dotnet", "add", "package", "Microsoft.EntityFrameworkCore.Sqlite", "--version", "10.0.*");
        await File.WriteAllTextAsync(Path.Combine(project, "User.cs"),
            """
            using Microsoft.EntityFrameworkCore;
            using Ztrata.Data;

            namespace seeded;

            public class User : Model<User>;

            public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
            {
                public DbSet<User> Users => Set<User>();
            }
            """, Token);
        await File.WriteAllTextAsync(Path.Combine(project, "Program.cs"),
            """
            using Microsoft.EntityFrameworkCore;
            using seeded;

            var builder = WebApplication.CreateBuilder(args);
            builder.AddZtrata(options => options.UseData<AppDb>(db => db.UseSqlite("Data Source=app.db")));

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<AppDb>().Database.EnsureCreated();
            }

            app.UseZtrata();
            app.Run();
            """, Token);
        await packages.RunInAsync(project, ztrata, "make:factory", "User");

        var problem = await packages.FailInAsync(project, ztrata, "db:seed");
        Assert.Contains("There are no seeders", problem);

        await File.WriteAllTextAsync(Path.Combine(project, "Seeders.cs"),
            """
            using Microsoft.EntityFrameworkCore;
            using seeded.Factories;
            using Ztrata.Data.Seeding;

            namespace seeded;

            public class UserSeeder : IDatabaseSeeder
            {
                public async Task SeedAsync(AppDb db, CancellationToken cancellationToken)
                {
                    await new UserFactory().CreateManyAsync(db, 5, cancellationToken);
                    Console.WriteLine($"{await db.Users.CountAsync(cancellationToken)} users");
                }
            }

            public class BrokenSeeder : IDatabaseSeeder
            {
                public Task SeedAsync() => throw new InvalidOperationException("Out of seeds");
            }
            """, Token);

        var output = await packages.RunInAsync(project, ztrata, "db:seed", "UserSeeder");
        Assert.Contains("5 users", output);
        Assert.Contains("Seeded UserSeeder", output);
        Assert.DoesNotContain("Now listening", output);

        problem = await packages.FailInAsync(project, ztrata, "db:seed", "BrokenSeeder");
        Assert.Contains("Out of seeds", problem);

        // The launch settings are what make this the Development environment.
        File.Delete(Path.Combine(project, "Properties", "launchSettings.json"));
        problem = await packages.FailInAsync(project, ztrata, "db:seed", "UserSeeder");
        Assert.Contains("--force", problem);

        output = await packages.RunInAsync(project, ztrata, "db:seed", "UserSeeder", "--force");
        Assert.Contains("10 users", output);
    }

    [Theory]
    [InlineData("react", "tsx")]
    [InlineData("vue", "vue", "vue")]
    [InlineData("svelte", "svelte", "svelte")]
    public async Task Cli_Creates_An_App_With_Pages_That_Can_Be_Published(string framework, string extension, params string[] option)
    {
        var (name, tools, published) = ($"My-{framework}", $"tools-{framework}", $"published-{framework}");
        await packages.RunAsync("dotnet", "tool", "install", "Ztrata.Cli", "--version", packages.Version, "--tool-path", tools);
        var output = await packages.RunAsync(Path.Combine(packages.Folder, tools, "ztrata"), ["new", name, "--inertia", .. option]);
        Assert.Contains("dotnet watch", output);

        var project = Path.Combine(packages.Folder, name);
        Assert.True(File.Exists(Path.Combine(project, ".gitignore")));
        Assert.False(Directory.Exists(Path.Combine(project, "frontends")));
        // Compares names exactly, since Windows would also find a file whose casing is wrong.
        var resources = Path.Combine(project, "Resources");
        var files = Directory.GetFiles(resources, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(resources, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal);
        Assert.Equal([framework == "react" ? "app.tsx" : "app.ts", $"pages/home.{extension}"], files);
        await packages.RunNpmAsync(project, "install", "--no-audit", "--no-fund");
        await packages.RunNpmAsync(project, "run", "typecheck");
        await AssertRunBuildsTheFrontendAsync(project);
        await AssertWatchStartsViteAsync(project);
        await packages.RunAsync("dotnet", "publish", name, "-o", published, "-warnaserror");

        var root = Path.Combine(packages.Folder, published);
        Assert.False(File.Exists(Path.Combine(root, "package.json")));
        Assert.False(File.Exists(Path.Combine(root, "tsconfig.json")));

        using var app = packages.Start(
            "dotnet", Path.Combine(published, $"{name}.dll"), "--urls", "http://127.0.0.1:0", "--contentRoot", root);
        try
        {
            using var client = new HttpClient { BaseAddress = await ReadAddressAsync(app.StandardOutput) };
            var html = await client.GetStringAsync("/", Token);
            Assert.Contains("\"message\":\"Hello from Ztrata\"", html);

            var script = Regex.Match(html, "src=\"(/build/[^\"]+)\"").Groups[1].Value;
            Assert.Contains("home", await client.GetStringAsync(script, Token));
        }
        finally
        {
            app.Kill(entireProcessTree: true);
            await app.WaitForExitAsync(Token);
        }
    }

    private async Task AssertRunBuildsTheFrontendAsync(string project)
    {
        Assert.False(Directory.Exists(Path.Combine(project, "wwwroot", "build")));

        using var run = packages.StartIn(project, "dotnet", "run", "--", "--urls", "http://127.0.0.1:0");
        try
        {
            using var client = new HttpClient { BaseAddress = await ReadAddressAsync(run.StandardOutput) };
            var html = await client.GetStringAsync("/", Token);
            var script = Regex.Match(html, "src=\"(/build/[^\"]+)\"").Groups[1].Value;
            Assert.Contains("home", await client.GetStringAsync(script, Token));
            Assert.False(File.Exists(Path.Combine(project, "node_modules", ".ztrata", "vite.json")));
        }
        finally
        {
            run.Kill(entireProcessTree: true);
            await run.WaitForExitAsync(Token);
        }
    }

    /// <summary>Watches an app while Vite's own port is taken, and then lets the app crash.</summary>
    private async Task AssertWatchStartsViteAsync(string project)
    {
        using var blocker = new TcpListener(IPAddress.IPv6Any, 5173) { Server = { DualMode = true } };
        try
        {
            blocker.Start();
        }
        catch (SocketException)
        {
            // Something else already uses the port, which does the same.
        }

        using var run = packages.StartIn(project, "dotnet", "watch", "--non-interactive", "run", "--", "--urls", "http://127.0.0.1:0");
        try
        {
            using var client = new HttpClient { BaseAddress = await ReadAddressAsync(run.StandardOutput) };
            var html = await client.GetStringAsync("/", Token);
            var scripts = Regex.Matches(html, "type=\"module\" src=\"([^\"]+)\"").Select(match => new Uri(match.Groups[1].Value)).ToList();
            Assert.Equal(2, scripts.Count);
            foreach (var script in scripts)
            {
                Assert.NotEqual(5173, script.Port);
                Assert.NotEmpty(await client.GetStringAsync(script, Token));
            }

            var state = Path.Combine(project, "node_modules", ".ztrata");
            using var json = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(state, "vite.json"), Token));
            using var vite = Process.GetProcessById(json.RootElement.GetProperty("pid").GetInt32());
            using var app = Process.GetProcessById(int.Parse(await File.ReadAllTextAsync(Path.Combine(state, "app.pid"), Token)));
            app.Kill();
            await vite.WaitForExitAsync(Token).WaitAsync(TimeSpan.FromSeconds(60), Token);
        }
        finally
        {
            run.Kill(entireProcessTree: true);
            await run.WaitForExitAsync(Token);
        }
    }

    /// <summary>The app picks a free port, and logs its address once it is ready.</summary>
    private static async Task<Uri> ReadAddressAsync(StreamReader output)
    {
        const string marker = "Now listening on: ";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));

        while (await output.ReadLineAsync(timeout.Token) is { } line)
        {
            var start = line.IndexOf(marker, StringComparison.Ordinal);
            if (start >= 0)
            {
                return new Uri(line[(start + marker.Length)..]);
            }
        }

        throw new InvalidOperationException("The app stopped before it was ready.");
    }
}
