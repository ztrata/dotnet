namespace Ztrata.Packaging.Tests;

public class PackageTests(PackagesFixture packages) : IClassFixture<PackagesFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public async Task App_Created_From_The_Template_Responds(string framework)
    {
        var folder = $"demo-{framework}";
        var output = $"app-{framework}";
        var hive = Path.Combine(packages.Folder, $"hive-{framework}");
        var template = Path.Combine(packages.Folder, "packages", $"Ztrata.Templates.{packages.Version}.nupkg");
        await packages.RunAsync("dotnet", "new", "install", template, "--debug:custom-hive", hive);
        await packages.RunAsync("dotnet", "new", "ztrata", "-n", "Demo", "-o", folder, "--debug:custom-hive", hive);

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
