using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ztrata.Security;

namespace Ztrata.Runtime.Tests.Security;

public sealed class CsrfTests
{
    private const string Url = "/transfers";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task Requests_From_Another_Site_Are_Refused(string method)
    {
        await using var app = await StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, method, Url, site: "cross-site", origin: "https://evil.test"));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, method, Url, origin: "https://evil.test"));
    }

    [Theory]
    [InlineData("same-origin", null, HttpStatusCode.OK)]
    [InlineData("same-origin", "http://localhost", HttpStatusCode.OK)]
    [InlineData("none", null, HttpStatusCode.OK)]
    [InlineData("same-site", "http://other.localhost", HttpStatusCode.Forbidden)]
    [InlineData("cross-site", null, HttpStatusCode.Forbidden)]
    [InlineData("cross-site", "http://localhost", HttpStatusCode.Forbidden)]
    [InlineData("anything", null, HttpStatusCode.Forbidden)]
    [InlineData(null, null, HttpStatusCode.OK)]
    [InlineData(null, "http://localhost", HttpStatusCode.OK)]
    [InlineData(null, "https://localhost", HttpStatusCode.Forbidden)]
    [InlineData(null, "http://localhost:8080", HttpStatusCode.Forbidden)]
    [InlineData(null, "null", HttpStatusCode.Forbidden)]
    public async Task Browser_Headers_Decide_Where_A_Request_Came_From(string? site, string? origin, HttpStatusCode expected)
    {
        await using var app = await StartAsync();

        Assert.Equal(expected, await SendAsync(app, "POST", Url, site, origin));
    }

    [Fact]
    public async Task Reading_From_Another_Site_Is_Allowed()
    {
        await using var app = await StartAsync();

        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, "GET", Url, site: "cross-site"));
    }

    [Fact]
    public async Task A_Signed_In_User_Is_Protected()
    {
        await using var app = await StartAsync(configureApp: app => app.MapGet("/login", () => Results.SignIn(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Ada")], "test")))));
        var login = await app.GetTestClient().GetAsync("/login", Token);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, "POST", Url, site: "same-origin", cookie: cookie));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, "POST", Url, site: "cross-site", cookie: cookie));
    }

    [Fact]
    public async Task Endpoints_Outside_The_Routes_Folder_Are_Protected()
    {
        await using var app = await StartAsync(configureApp: app => app.MapPost("/mapped", () => "changed"));

        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, "POST", "/mapped", site: "cross-site"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, "POST", "/mapped", site: "same-origin"));
    }

    [Theory]
    [InlineData("Bearer abc", HttpStatusCode.OK)]
    [InlineData("ApiKey abc", HttpStatusCode.OK)]
    [InlineData("Basic abc", HttpStatusCode.Forbidden)]
    [InlineData("basic abc", HttpStatusCode.Forbidden)]
    [InlineData("Digest abc", HttpStatusCode.Forbidden)]
    [InlineData("Negotiate abc", HttpStatusCode.Forbidden)]
    [InlineData("NTLM abc", HttpStatusCode.Forbidden)]
    public async Task Only_Credentials_That_Browsers_Do_Not_Add_Skip_The_Check(string authorization, HttpStatusCode expected)
    {
        await using var app = await StartAsync();

        Assert.Equal(expected, await SendAsync(app, "POST", Url, site: "cross-site", authorization: authorization));
    }

    [Theory]
    [InlineData("cross-site", null, HttpStatusCode.Forbidden)]
    [InlineData(null, "https://evil.test", HttpStatusCode.Forbidden)]
    [InlineData("same-origin", null, HttpStatusCode.OK)]
    [InlineData(null, null, HttpStatusCode.OK)]
    public async Task A_Token_Does_Not_Skip_The_Check_When_There_Are_Cookies(string? site, string? origin, HttpStatusCode expected)
    {
        await using var app = await StartAsync();

        Assert.Equal(expected, await SendAsync(app, "POST", Url, site, origin, authorization: "Bearer abc", cookie: "session=abc"));
    }

    [Theory]
    [InlineData("https://app.example.com/transfers", "app.example.com:443", "https://app.example.com", HttpStatusCode.OK)]
    [InlineData("http://app.example.com/transfers", "app.example.com:80", "http://app.example.com", HttpStatusCode.OK)]
    [InlineData("https://app.example.com/transfers", "App.Example.com", "https://app.example.com", HttpStatusCode.OK)]
    [InlineData("https://app.example.com/transfers", "app.example.com:80", "https://app.example.com", HttpStatusCode.Forbidden)]
    [InlineData("http://app.example.com/transfers", "app.example.com:443", "http://app.example.com", HttpStatusCode.Forbidden)]
    public async Task The_Default_Port_Is_The_Same_As_No_Port(string url, string host, string origin, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        var request = CreateRequest("POST", url, origin: origin);
        request.Headers.Host = host;

        using var response = await app.GetTestClient().SendAsync(request, Token);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Turning_Off_Antiforgery_Does_Not_Skip_The_Check()
    {
        await using var app = await StartAsync(configureApp: app =>
        {
            app.MapPost("/disabled", () => "changed").DisableAntiforgery();
            app.MapPost("/not-required", [RequireAntiforgeryToken(false)] () => "changed");
        });

        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, "POST", "/disabled", site: "cross-site"));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, "POST", "/not-required", site: "cross-site"));
    }

    [Fact]
    public async Task An_Endpoint_Outside_The_Routes_Folder_Can_Opt_Out()
    {
        await using var app = await StartAsync(configureApp: app => app.MapPost("/mapped", [AllowCrossSite] () => "changed"));

        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, "POST", "/mapped", site: "cross-site"));
    }

    [Fact]
    public async Task A_Route_Can_Opt_Out()
    {
        await using var app = await StartAsync();

        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, "POST", "/transfers/webhook", site: "cross-site"));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, "PUT", "/transfers/webhook", site: "cross-site"));
    }

    [Fact]
    public async Task Apps_Without_Cookies_Are_Not_Checked()
    {
        await using var plain = await StartAsync(cookies: false);
        await using var bearer = await StartAsync(cookies: false, services => services.AddAuthentication().AddBearerToken());

        Assert.Equal(HttpStatusCode.OK, await SendAsync(plain, "POST", Url, site: "cross-site"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(bearer, "POST", Url, site: "cross-site"));
    }

    [Fact]
    public async Task Apps_Without_Cookies_Can_Turn_It_On()
    {
        await using var app = await StartAsync(cookies: false, configure: options => options.UseCsrfProtection());

        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, "POST", Url, site: "cross-site"));
    }

    [Theory]
    [InlineData("https://app.example.com", HttpStatusCode.OK)]
    [InlineData("https://xn--bcher-kva.example:8443", HttpStatusCode.OK)]
    [InlineData("http://app.example.com", HttpStatusCode.Forbidden)]
    [InlineData("https://app.example.com:8443", HttpStatusCode.Forbidden)]
    [InlineData("https://app.example.com.evil.test", HttpStatusCode.Forbidden)]
    public async Task Trusted_Origins_Are_Allowed(string origin, HttpStatusCode expected)
    {
        await using var app = await StartAsync(configure: options => options.UseCsrfProtection(csrf =>
        {
            csrf.Trust("https://App.Example.com:443/");
            csrf.Trust("https://bücher.example:8443");
        }));

        Assert.Equal(expected, await SendAsync(app, "POST", Url, site: "cross-site", origin: origin));
        Assert.Equal(expected, await SendAsync(app, "POST", Url, origin: origin));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("*")]
    [InlineData("app.example.com")]
    [InlineData("https://*.example.com")]
    [InlineData("https://app.example.com/path")]
    [InlineData("https://app.example.com?query")]
    [InlineData("https://user@app.example.com")]
    [InlineData("ftp://app.example.com")]
    public void Only_Origins_Can_Be_Trusted(string origin) =>
        Assert.Throws<ArgumentException>(() => new CsrfOptions().Trust(origin));

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    public async Task A_Refused_Request_Is_Only_Explained_In_Development(string environment, bool isExplained)
    {
        await using var app = await StartAsync(environment: environment);

        var response = await app.GetTestClient().SendAsync(CreateRequest("POST", Url, origin: "https://localhost"), Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var detail = (await response.Content.ReadFromJsonAsync<ProblemDetails>(Token))!.Detail!;
        Assert.Equal(isExplained, detail.Contains("[AllowCrossSite]"));
        Assert.Equal(isExplained, detail.Contains("this app is at http://localhost"));
    }

    /// <summary>Providers such as Apple send the user back with a POST from their own site.</summary>
    [Fact]
    public async Task Sign_In_Providers_Can_Post_Back()
    {
        await using var app = await StartAsync(configureServices: services =>
            services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, PostBackHandler>("provider", null));

        Assert.Equal(HttpStatusCode.Accepted, await SendAsync(app, "POST", "/signin-provider", site: "cross-site"));
    }

    private static async Task<WebApplication> StartAsync(
        bool cookies = true,
        Action<IServiceCollection>? configureServices = null,
        Action<ZOptions>? configure = null,
        Action<WebApplication>? configureApp = null,
        string environment = "Production")
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<Routes.Binding.Database>();
        if (cookies)
        {
            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
        }

        configureServices?.Invoke(builder.Services);
        builder.AddZtrata(configure);

        var app = builder.Build();
        app.UseZtrata();
        configureApp?.Invoke(app);
        await app.StartAsync(Token);
        return app;
    }

    private static async Task<HttpStatusCode> SendAsync(
        WebApplication app, string method, string url,
        string? site = null, string? origin = null, string? authorization = null, string? cookie = null)
    {
        using var response = await app.GetTestClient().SendAsync(CreateRequest(method, url, site, origin, authorization, cookie), Token);
        return response.StatusCode;
    }

    private static HttpRequestMessage CreateRequest(
        string method, string url, string? site = null, string? origin = null, string? authorization = null, string? cookie = null)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        foreach (var (name, value) in new[]
            { ("Sec-Fetch-Site", site), ("Origin", origin), ("Authorization", authorization), ("Cookie", cookie) })
        {
            if (value is not null)
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }
        }

        return request;
    }

    private sealed class PostBackHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder), IAuthenticationRequestHandler
    {
        public Task<bool> HandleRequestAsync()
        {
            Response.StatusCode = StatusCodes.Status202Accepted;
            return Task.FromResult(Request.Path == "/signin-provider");
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
    }
}
