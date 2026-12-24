using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Runtime.Tests.Routes.Binding;

namespace Ztrata.Runtime.Tests;

public sealed class RoutingTests : IAsyncLifetime
{
    private static readonly Order Order = new("tea", 2);

    private readonly WebApplication _app = CreateApp(services => services.AddSingleton<Database>());
    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _app.StartAsync(Token);
        _client = _app.GetTestClient();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    [Fact]
    public async Task Query_Values_Are_Parsed()
    {
        var values = await _client.GetFromJsonAsync<QueryValues>(
            "/binding/query?required=5&text=hi&color=red&page=3&date=2026-01-02T03:04:05Z", Token);

        Assert.Equal(new QueryValues(5, "hi", Color.Red, 3, new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)), values);
        Assert.Equal(DateTimeKind.Utc, values!.Date!.Value.Kind);
    }

    [Fact]
    public async Task Missing_Query_Values_Use_Their_Defaults() => Assert.Equal(
        new QueryValues(5, null, Color.Green, 1, null),
        await _client.GetFromJsonAsync<QueryValues>("/binding/query?required=5", Token));

    [Theory]
    [InlineData("/binding/query", "'required' is required.")]
    [InlineData("/binding/query?required=x", "'required' is not valid.")]
    [InlineData("/binding/query?required=1&color=blue", "'color' is not valid.")]
    public async Task Bad_Query_Values_Return_400(string url, string message)
    {
        var response = await _client.GetAsync(url, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await ReadDetail(response));
    }

    [Theory]
    [InlineData("/binding/7", HttpStatusCode.OK)]
    [InlineData("/binding/0", HttpStatusCode.NotFound)]
    [InlineData("/binding/abc", HttpStatusCode.NotFound)]
    public async Task Route_Values_Are_Constrained_By_Type(string url, HttpStatusCode expected) =>
        Assert.Equal(expected, (await _client.GetAsync(url, Token)).StatusCode);

    [Fact]
    public async Task Json_Body_And_Registered_Class_Are_Told_Apart()
    {
        var response = await _client.PostAsJsonAsync("/binding/body", Order, Token);

        Assert.Equal("2 tea in db", await response.Content.ReadAsStringAsync(Token));
    }

    [Theory]
    [InlineData("{ \"item\": 5 }", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("null", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("tea", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task Bad_Bodies_Are_Rejected(string body, string contentType, HttpStatusCode expected)
    {
        var response = await _client.PostAsync("/binding/body", new StringContent(body, Encoding.UTF8, contentType), Token);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Nullable_Body_Is_Optional()
    {
        var response = await _client.PutAsync("/binding/body", null, Token);

        Assert.Equal("none", await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task Collections_Are_Read_From_The_Body()
    {
        var response = await _client.PatchAsJsonAsync("/binding/body", new[] { Order, Order }, Token);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("2", Assert.Single(response.Headers.GetValues("X-Count")));
    }

    [Fact]
    public async Task Derived_Types_Keep_Their_Properties()
    {
        var response = await _client.DeleteAsync("/binding/1", Token);

        Assert.Equal("""{"barks":true,"name":"Rex 1"}""", await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task Authorize_Attributes_Are_Enforced()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/secret", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsync("/secret", null, Token)).StatusCode);
    }

    [Fact]
    public void Forgetting_To_Register_A_Service_Fails_At_Startup()
    {
        var error = Assert.Throws<InvalidOperationException>(() => CreateApp(_ => { }));

        Assert.Contains("POST /binding/body has more than one parameter that is not a registered service", error.Message);
    }

    private static async Task<string> ReadDetail(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Token))!.Detail!;

    private static WebApplication CreateApp(Action<IServiceCollection> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme).AddBearerToken();
        builder.Services.AddAuthorization();
        configure(builder.Services);
        builder.AddZtrata();

        var app = builder.Build();
        app.UseZtrata();
        return app;
    }
}
