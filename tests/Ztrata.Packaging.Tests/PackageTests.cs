namespace Ztrata.Packaging.Tests;

public class PackageTests(PackagesFixture packages) : IClassFixture<PackagesFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task App_Created_From_The_Template_Responds()
    {
        var hive = Path.Combine(packages.Folder, "hive");
        var template = Path.Combine(packages.Folder, "packages", $"Ztrata.Templates.{packages.Version}.nupkg");
        await packages.RunAsync("dotnet", "new", "install", template, "--debug:custom-hive", hive);
        await packages.RunAsync("dotnet", "new", "ztrata", "-n", "Demo", "--debug:custom-hive", hive);

        var project = await File.ReadAllTextAsync(Path.Combine(packages.Folder, "Demo", "Demo.csproj"), Token);
        Assert.Contains($"Include=\"Ztrata\" Version=\"{packages.Version}\"", project);

        await packages.RunAsync("dotnet", "build", "Demo", "-o", "app");

        using var app = packages.Start("dotnet", Path.Combine("app", "Demo.dll"), "--urls", "http://127.0.0.1:0");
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
