using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Inertia.Tests;

public sealed class InertiaTests : IAsyncLifetime
{
    private readonly string _root = Directory.CreateTempSubdirectory("ztrata-inertia-").FullName;
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        WriteManifest("app-1.js");
        _app = await StartAsync("Production", options =>
        {
            options.Share(context => new { Path = context.Request.Path.Value, Page = "shared" });
            options.Share(async _ =>
            {
                await Task.Yield();
                return new Dictionary<string, object?> { ["user"] = new { Name = "Ada" } };
            });
        });
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task First_Visit_Is_Html_With_The_Page_Inside()
    {
        var response = await _client.GetAsync("/items?page=2", Token);
        var html = await response.Content.ReadAsStringAsync(Token);

        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("X-Inertia", response.Headers.Vary);
        Assert.Contains("""<div id="app"></div>""", html);

        var json = Regex.Match(html, """<script data-page="app" type="application/json">(.*?)</script>""").Groups[1].Value;
        var page = JsonDocument.Parse(json).RootElement;
        Assert.Equal("Items/Index", page.GetProperty("component").GetString());
        Assert.Equal("/items?page=2", page.GetProperty("url").GetString());
        Assert.Equal("</script><b>", page.GetProperty("props").GetProperty("text").GetString());
    }

    [Fact]
    public async Task Html_Loads_The_Built_Files()
    {
        var html = await _client.GetStringAsync("/items", Token);

        Assert.Contains("""<script type="module" src="/build/app-1.js"></script>""", html);
        Assert.Contains("""<link rel="modulepreload" href="/build/shared.js">""", html);
        Assert.True(html.IndexOf("shared.css", StringComparison.Ordinal) < html.IndexOf("app.css", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Built_Files_Are_Served()
    {
        await File.WriteAllTextAsync(Path.Combine(_root, "build", "app-1.js"), "start()", Token);

        var response = await _client.GetAsync("/build/app-1.js", Token);

        Assert.Equal("text/javascript", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("start()", await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task Later_Visits_Are_Json()
    {
        var response = await SendAsync(HttpMethod.Get, "/items");
        var page = await ReadPageAsync(response);
        var props = page.GetProperty("props");

        Assert.Equal("true", Assert.Single(response.Headers.GetValues("X-Inertia")));
        Assert.Contains("X-Inertia", response.Headers.Vary);
        Assert.Equal(
            ["errors", "now", "numbers", "page", "path", "shape", "text", "user"],
            props.EnumerateObject().Select(static prop => prop.Name).Order());
        Assert.Equal(1, props.GetProperty("page").GetInt32());
        Assert.Equal("{}", props.GetProperty("errors").GetRawText());
        Assert.Equal("[1,2]", props.GetProperty("numbers").GetRawText());
        Assert.Equal("""{"$type":"circle","radius":2}""", props.GetProperty("shape").GetRawText());
        Assert.Equal("""{"default":["slow"],"charts":["chart"]}""", page.GetProperty("deferredProps").GetRawText());
    }

    [Theory]
    [InlineData("Items/Index", "secret,slow", "", "errors,now,secret,slow")]
    [InlineData("Items/Index", "user.name", "", "errors,now,user")]
    [InlineData("Items/Index", "page,text", "text", "errors,now,page")]
    [InlineData("Items/Index", "", "page,numbers,shape,user.name,now", "errors,now,path,text,user")]
    [InlineData("Other", "secret", "", "errors,now,numbers,page,path,shape,text,user")]
    public async Task Partial_Reloads_Get_What_They_Ask_For(string component, string only, string except, string expected)
    {
        var page = await ReadPageAsync(await SendAsync(HttpMethod.Get, "/items", headers:
        [
            ("X-Inertia-Partial-Component", component),
            ("X-Inertia-Partial-Data", only),
            ("X-Inertia-Partial-Except", except),
        ]));

        Assert.Equal(expected.Split(','), page.GetProperty("props").EnumerateObject().Select(static prop => prop.Name).Order());
        Assert.Equal(component == "Other", page.TryGetProperty("deferredProps", out _));
    }

    [Fact]
    public async Task New_Builds_Make_Open_Pages_Reload()
    {
        var old = await GetVersionAsync();
        WriteManifest("app-2.js");

        var response = await SendAsync(HttpMethod.Get, "/items?page=3", version: old);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("http://localhost/items?page=3", Header(response, "X-Inertia-Location"));
        Assert.NotEqual(old, Header(response, "X-Inertia-Version"));
        Assert.Equal(HttpStatusCode.SeeOther, (await SendAsync(HttpMethod.Put, "/items", version: old)).StatusCode);
    }

    [Fact]
    public async Task Redirects_Are_Followed_With_Get()
    {
        Assert.Equal(HttpStatusCode.SeeOther, (await SendAsync(HttpMethod.Put, "/items")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await _client.PutAsync("/items", null, Token)).StatusCode);
    }

    [Fact]
    public async Task Redirects_To_A_Fragment_Are_Left_To_Inertia()
    {
        var response = await SendAsync(HttpMethod.Post, "/items", """{ "name": "tea" }""");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("http://localhost/items#tea", Header(response, "X-Inertia-Redirect"));
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Location_Leaves_The_App()
    {
        var response = await SendAsync(HttpMethod.Delete, "/items");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("https://example.com/bye", Header(response, "X-Inertia-Location"));
        Assert.Equal(
            "https://example.com/bye", (await _client.DeleteAsync("/items", Token)).Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("""{ }""", "name", "The Name field is required.")]
    [InlineData("""{ "name": "tea", "lines": [{ "count": 1 }, { "count": 9 }] }""", "lines.1.count", "between 1 and 5")]
    [InlineData("""{ "name": "tea", "price": "cheap" }""", "price", "The value is not valid.")]
    public async Task Invalid_Forms_Go_Back_With_Errors_That_Show_Once(string json, string field, string message)
    {
        var rejected = await SendAsync(HttpMethod.Post, "/items", json, headers: [("Referer", "http://localhost/items?page=4")]);
        Assert.Equal(HttpStatusCode.SeeOther, rejected.StatusCode);
        Assert.Equal("http://localhost/items?page=4", rejected.Headers.Location?.OriginalString);

        var setCookie = Header(rejected, "Set-Cookie");
        Assert.Contains("httponly", setCookie);
        var cookie = ("Cookie", setCookie.Split(';')[0]);

        var shown = await SendAsync(HttpMethod.Get, "/items?page=4", headers: [cookie]);
        var error = Assert.Single(ReadErrors(await ReadPageAsync(shown)).EnumerateObject());
        Assert.Equal(field, error.Name);
        Assert.Contains(message, error.Value.GetString());
        Assert.Contains("ztrata.errors=;", Header(shown, "Set-Cookie"));

        var bag = await SendAsync(HttpMethod.Get, "/items", headers: [cookie, ("X-Inertia-Error-Bag", "create")]);
        Assert.True(ReadErrors(await ReadPageAsync(bag)).GetProperty("create").TryGetProperty(field, out _));

        var prefetch = await SendAsync(HttpMethod.Get, "/items", headers: [cookie, ("Purpose", "prefetch")]);
        Assert.Empty(ReadErrors(await ReadPageAsync(prefetch)).EnumerateObject());
        Assert.False(prefetch.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Many_Errors_Still_Fit_In_A_Cookie()
    {
        var lines = string.Join(',', Enumerable.Repeat("""{ "count": 9 }""", 500));
        var rejected = await SendAsync(HttpMethod.Post, "/items", $$"""{ "name": "tea", "lines": [{{lines}}] }""");

        var cookie = Header(rejected, "Set-Cookie");
        Assert.InRange(cookie.Length, 1000, 4096);
        var shown = await SendAsync(HttpMethod.Get, "/items", headers: [("Cookie", cookie.Split(';')[0])]);
        Assert.True(ReadErrors(await ReadPageAsync(shown)).TryGetProperty("lines.0.count", out _));
    }

    [Theory]
    [InlineData("https://evil.example/items")]
    [InlineData("nonsense")]
    public async Task Invalid_Forms_Never_Go_Back_To_Another_Site(string referer)
    {
        var response = await SendAsync(HttpMethod.Post, "/items", "{ }", headers: [("Referer", referer)]);

        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Invalid_Pages_Do_Not_Redirect_To_Themselves()
    {
        const string url = "http://localhost/items?page=0";

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, url, headers: [("Referer", url)])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, url)).StatusCode);
        Assert.Equal(
            HttpStatusCode.SeeOther,
            (await SendAsync(HttpMethod.Get, url, headers: [("Referer", "http://localhost/items")])).StatusCode);
    }

    [Fact]
    public async Task Other_Clients_Still_Get_400()
    {
        var response = await _client.PostAsync("/items", new StringContent("{ }", Encoding.UTF8, "application/json"), Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Changed_Cookies_Are_Ignored()
    {
        var response = await SendAsync(HttpMethod.Get, "/items", headers: [("Cookie", "ztrata.errors=AAAA")]);

        Assert.Empty(ReadErrors(await ReadPageAsync(response)).EnumerateObject());
    }

    [Fact]
    public async Task Development_Uses_The_Dev_Server()
    {
        await using var app = await StartAsync("Development", static options => options.Vite.ReactRefresh = true);

        var html = await app.GetTestClient().GetStringAsync("/items", Token);

        Assert.Contains("http://localhost:5173/@vite/client", html);
        Assert.Contains("http://localhost:5173/Resources/app.ts", html);
        Assert.Contains("window.$RefreshReg$ = () => {};", html);
        Assert.DoesNotContain("/build/", html);
    }

    [Fact]
    public async Task Forgetting_To_Turn_On_Inertia_Is_Explained()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.AddZtrata();
        await using var app = builder.Build();
        app.UseZtrata();
        await app.StartAsync(Token);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => app.GetTestClient().GetAsync("/items", Token));

        Assert.Contains("options.UseInertia()", error.Message);
    }

    [Fact]
    public async Task Turning_On_Inertia_Twice_Combines_The_Options()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = _root });
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.AddZtrata(options => options
            .UseInertia(inertia => inertia.Version = "")
            .UseInertia(inertia => inertia.Share(_ => new { Extra = 1 })));
        await using var app = builder.Build();
        app.UseZtrata();
        await app.StartAsync(Token);

        var request = new HttpRequestMessage(HttpMethod.Get, "/items") { Headers = { { "X-Inertia", "true" } } };
        var page = await ReadPageAsync(await app.GetTestClient().SendAsync(request, Token));

        Assert.Equal(1, page.GetProperty("props").GetProperty("extra").GetInt32());
    }

    private async Task<WebApplication> StartAsync(string environment, Action<InertiaOptions> configure)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment, WebRootPath = _root });
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.AddZtrata(options => options.UseInertia(configure));

        var app = builder.Build();
        app.UseZtrata();
        await app.StartAsync(Token);
        return app;
    }

    private void WriteManifest(string file)
    {
        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(_root, "build")).FullName, "manifest.json");
        var modified = File.Exists(path) ? File.GetLastWriteTimeUtc(path).AddSeconds(5) : DateTime.UtcNow;
        File.WriteAllText(path,
            $$"""
            {
              "Resources/app.ts": { "file": "{{file}}", "isEntry": true, "imports": ["_shared.js"], "css": ["app.css"] },
              "_shared.js": { "file": "shared.js", "css": ["shared.css"], "imports": ["Resources/app.ts"] }
            }
            """);
        File.SetLastWriteTimeUtc(path, modified);
    }

    private async Task<string> GetVersionAsync()
    {
        var html = await _client.GetStringAsync("/items", Token);
        return Regex.Match(html, "\"version\":\"([^\"]+)\"").Groups[1].Value;
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, string? json = null, string? version = null, (string Name, string Value)[]? headers = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-Inertia", "true");
        request.Headers.Add("X-Inertia-Version", version ?? await GetVersionAsync());
        foreach (var (name, value) in headers ?? [])
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return await _client.SendAsync(request, Token);
    }

    private static async Task<JsonElement> ReadPageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token)).RootElement;
    }

    private static JsonElement ReadErrors(JsonElement page) => page.GetProperty("props").GetProperty("errors");

    private static string Header(HttpResponseMessage response, string name) => Assert.Single(response.Headers.GetValues(name));
}
