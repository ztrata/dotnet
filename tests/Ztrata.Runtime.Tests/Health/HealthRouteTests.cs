using System.Net;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ztrata.Health;
using Ztrata.Queues;
using Ztrata.Runtime.Tests.Routes.Binding;

namespace Ztrata.Runtime.Tests.Health;

public sealed class HealthRouteTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/health", HttpStatusCode.OK, "Healthy")]
    [InlineData("/health/broken", HttpStatusCode.ServiceUnavailable, "Unhealthy")]
    [InlineData("/health/all", HttpStatusCode.Unauthorized, "")]
    [InlineData("/queue-health", HttpStatusCode.OK, "Healthy")]
    public async Task Url_Responds_With_The_Checks_It_Is_For(string url, HttpStatusCode status, string body)
    {
        await using var app = CreateApp(static options => options.UseQueue().WithHealthChecks(url: "/queue-health"));
        await app.StartAsync(Token);

        var response = await app.GetTestClient().GetAsync(url, Token);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(body, await response.Content.ReadAsStringAsync(Token));
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/queue-health")]
    public async Task Only_Reading_Is_Allowed(string url)
    {
        await using var app = CreateApp(static options => options.UseQueue().WithHealthChecks(url: "/queue-health"));
        await app.StartAsync(Token);
        var client = app.GetTestClient();

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(new(HttpMethod.Head, url), Token)).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PostAsync(url, null, Token)).StatusCode);
    }

    [Fact]
    public void Url_That_A_Route_File_Has_Fails_At_Startup()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            CreateApp(static options => options.UseQueue().WithHealthChecks(url: "/Health/broken/")));

        Assert.Contains("'queue' has the URL '/Health/broken/', but a file in the Routes folder does too", error.Message);
    }

    [Fact]
    public void Two_Checks_With_The_Same_Url_Fail_At_Startup()
    {
        var error = Assert.Throws<InvalidOperationException>(() => CreateApp(static options =>
            options.UseQueue().WithHealthChecks(url: "/a").WithHealthChecks(url: "/a", name: "other")));

        Assert.Contains("More than one health check has the URL '/a'", error.Message);
    }

    [Fact]
    public void Url_Must_Start_With_A_Slash() => Assert.Throws<ArgumentException>("url", () =>
        CreateApp(static options => options.UseQueue().WithHealthChecks(url: "health")));

    [Fact]
    public async Task Unknown_Check_Fails_At_Startup()
    {
        await using var app = CreateApp(static _ => { });

        // Without this, the route would say that all is well whatever happens.
        foreach (var route in new HealthChecksAttribute[] { new("quue"), new() { Except = ["quue"] } })
        {
            var error = Assert.Throws<InvalidOperationException>(() => HealthRegistration.MapRoute(app, "/x", "Routes/X.cs", route));
            Assert.Equal(
                "'Routes/X.cs' has a [HealthChecks] for 'quue', but there is no health check with that name. The app has: broken, working.",
                error.Message);
        }
    }

    private static WebApplication CreateApp(Action<ZOptions> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme).AddBearerToken();
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<Database>();
        builder.AddZtrata(configure);

        var app = builder.Build();
        app.UseZtrata();
        return app;
    }
}
