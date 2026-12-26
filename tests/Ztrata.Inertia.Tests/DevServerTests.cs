using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Ztrata.Inertia.Tests;

public sealed class DevServerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ztrata-vite-").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Pages_Use_The_Address_That_Vite_Got()
    {
        using var vite = new TcpListener(IPAddress.Loopback, 0);
        vite.Start();
        var url = $"http://127.0.0.1:{((IPEndPoint)vite.LocalEndpoint).Port}";
        AddFrontend();
        WriteState(url, Environment.ProcessId);

        var (status, html) = await VisitAsync();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains($"{url}/@vite/client", html);
    }

    [Fact]
    public async Task A_Dev_Server_From_Dotnet_Watch_Is_Left_Alone()
    {
        using var vite = new TcpListener(IPAddress.Loopback, 0);
        vite.Start();
        AddFrontend();
        AddManifest();
        WriteState($"http://127.0.0.1:{((IPEndPoint)vite.LocalEndpoint).Port}", Environment.ProcessId, stopsWithApp: true);

        var (_, html) = await VisitAsync(static vite => vite.BuildCommand = null);

        Assert.Contains("/build/app-1.js", html);
    }

    [Fact]
    public async Task An_Address_Left_By_A_Stopped_Vite_Is_Ignored()
    {
        using var other = new TcpListener(IPAddress.Loopback, 0);
        other.Start();
        AddFrontend();
        WriteState($"http://127.0.0.1:{((IPEndPoint)other.LocalEndpoint).Port}", int.MaxValue);

        AddManifest();
        var (status, html) = await VisitAsync(static vite => vite.BuildCommand = null);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("/build/app-1.js", html);
        Assert.DoesNotContain("@vite/client", html);
    }

    [Fact]
    public async Task A_Set_Address_Is_Used_As_It_Is()
    {
        var (_, html) = await VisitAsync(static vite => vite.DevServer = "https://vite.test/");

        Assert.Contains("https://vite.test/@vite/client", html);
    }

    [Fact]
    public async Task The_Frontend_Is_Built_Before_The_App_Starts()
    {
        AddFrontend();
        AddManifest("dist");
        var move = OperatingSystem.IsWindows() ? "move" : "mv";

        var (status, html) = await VisitAsync(vite => vite.BuildCommand = $"{move} dist wwwroot");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("/build/app-1.js", html);
    }

    [Fact]
    public async Task A_Failed_Build_Stops_The_App()
    {
        AddFrontend();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => VisitAsync(static vite => vite.BuildCommand = "exit 3"));

        Assert.Contains("'exit 3' stopped with exit code 3", error.Message);
    }

    [Fact]
    public async Task Missing_Packages_Are_Explained()
    {
        await File.WriteAllTextAsync(Path.Combine(_root, "package.json"), "{}", Token);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => VisitAsync());

        Assert.Contains("Run 'npm install'", error.Message);
    }

    [Fact]
    public async Task An_App_Without_A_Frontend_Folder_Uses_Its_Built_Files()
    {
        AddManifest();

        var (_, html) = await VisitAsync();

        Assert.Contains("/build/app-1.js", html);
    }

    private void AddManifest(string webRoot = "wwwroot") => File.WriteAllText(
        Path.Combine(Directory.CreateDirectory(Path.Combine(_root, webRoot, "build")).FullName, "manifest.json"),
        """{ "Resources/app.ts": { "file": "app-1.js", "isEntry": true } }""");

    private void AddFrontend()
    {
        File.WriteAllText(Path.Combine(_root, "package.json"), "{}");
        Directory.CreateDirectory(Path.Combine(_root, "node_modules", ".ztrata"));
    }

    private void WriteState(string url, int pid, bool stopsWithApp = false) => File.WriteAllText(
        Path.Combine(_root, "node_modules", ".ztrata", "vite.json"), JsonSerializer.Serialize(new { url, pid, stopsWithApp }));

    /// <summary>Uses a real server, since Vite is only looked for when a browser could visit.</summary>
    private async Task<(HttpStatusCode Status, string Text)> VisitAsync(Action<ViteOptions>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development",
            ContentRootPath = _root,
        });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddZtrata(options => options.UseInertia(inertia => configure?.Invoke(inertia.Vite)));
        await using var app = builder.Build();
        app.UseZtrata();
        await app.StartAsync(Token);

        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var response = await client.GetAsync("/items", Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Token));
    }
}
