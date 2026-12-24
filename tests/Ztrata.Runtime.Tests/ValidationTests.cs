using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ztrata.Runtime.Tests.Routes.Binding;
using Ztrata.Runtime.Tests.Routes.Validation;

namespace Ztrata.Runtime.Tests;

public sealed class ValidationTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<Database>().AddScoped<TakenNames>();
        builder.AddZtrata();
        _app = builder.Build();
        _app.UseZtrata();
        await _app.StartAsync(Token);
        _client = _app.GetTestClient();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    [Theory]
    [InlineData("""{ "name": "Ada" }""")]
    [InlineData("""{ "name": "Ada", "e_mail": "ada@example.com", "age": 30, "address": { "city": "London" }, "items": [{ "count": 1 }] }""")]
    public async Task Valid_Bodies_Reach_The_Handler(string json)
    {
        var response = await SendAsync(HttpMethod.Post, "/validation/signup", json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Ada", await response.Content.ReadAsStringAsync(Token));
    }

    [Theory]
    [InlineData("""{ }""", "name", "The Name field is required.")]
    [InlineData("""{ "name": "much too long" }""", "name", "maximum length of 10")]
    [InlineData("""{ "name": "Ada", "e_mail": "nope" }""", "e_mail", "The Email field is not a valid e-mail address.")]
    [InlineData("""{ "name": "Ada", "age": 5 }""", "age", "Age in years")]
    [InlineData("""{ "name": "Ada", "address": { } }""", "address.city", "The City field is required.")]
    [InlineData("""{ "name": "Ada", "address": { "city": "London", "previous": { } } }""", "address.previous.city", "required")]
    [InlineData("""{ "name": "Ada", "items": [{ "count": 1 }, { "count": 9 }] }""", "items[1].count", "between 1 and 5")]
    [InlineData("""{ "name": "Ada", "named": { "Big": { "count": 9 } } }""", "named[Big].count", "between 1 and 5")]
    [InlineData("""{ "name": "Ada", "fixed": [{ "count": 9 }] }""", "fixed[0].count", "between 1 and 5")]
    [InlineData("""{ "name": "Ada", "pet": { "$type": "cat", "name": "Tom", "lives": 10 } }""", "pet.lives", "between 0 and 9")]
    [InlineData("""{ "name": "Ada", "pet": { "$type": "cat" } }""", "pet.name", "required")]
    public async Task Broken_Rules_Are_Reported_By_Their_Json_Path(string json, string path, string message)
    {
        var (key, messages) = Assert.Single(await ReadErrorsAsync(await SendAsync(HttpMethod.Post, "/validation/signup", json)));

        Assert.Equal(path, key);
        Assert.Contains(message, Assert.Single(messages));
    }

    [Fact]
    public async Task Every_Broken_Rule_Is_Reported()
    {
        var errors = await ReadErrorsAsync(await SendAsync(
            HttpMethod.Post, "/validation/signup", """{ "name": "taken", "e_mail": "nope", "age": 5 }"""));

        // The name is not looked up yet, as that only happens once everything else is right.
        Assert.Equal(["age", "e_mail"], errors.Keys.Order());
    }

    [Fact]
    public async Task Custom_Rules_Can_Use_Services()
    {
        var errors = await ReadErrorsAsync(await SendAsync(HttpMethod.Post, "/validation/signup", """{ "name": "taken" }"""));

        Assert.Equal(["That name is taken."], errors["name"]);
        Assert.Equal(["Try another."], errors["e_mail"]);
        Assert.Equal(["Could not sign up."], errors[""]);
    }

    [Theory]
    [InlineData("""{ "start": 0, "end": -1 }""", "start")]
    [InlineData("""{ "start": 5, "end": 1 }""", "end")]
    public async Task Validatable_Objects_Are_Asked_Once_Their_Properties_Are_Valid(string json, string path) =>
        Assert.Equal(path, Assert.Single(await ReadErrorsAsync(await SendAsync(HttpMethod.Post, "/validation/period", json))).Key);

    [Fact]
    public async Task Missing_Optional_Bodies_Are_Not_Checked() =>
        Assert.Equal("none", await (await _client.PutAsync("/validation/period", null, Token)).Content.ReadAsStringAsync(Token));

    [Theory]
    [InlineData("[]", "")]
    [InlineData("""[{ "count": 0 }]""", "[0].count")]
    public async Task Collections_Can_Be_The_Whole_Body(string json, string path) =>
        Assert.Equal(path, Assert.Single(await ReadErrorsAsync(await SendAsync(HttpMethod.Put, "/validation/signup", json))).Key);

    [Fact]
    public async Task Query_Values_Are_Checked()
    {
        Assert.Equal("1 ", await _client.GetStringAsync("/validation/signup", Token));

        var errors = await ReadErrorsAsync(await _client.GetAsync("/validation/signup?page=0&search=a", Token));
        Assert.Equal(["page", "search"], errors.Keys.Order());
    }

    private static async Task<IDictionary<string, string[]>> ReadErrorsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Token))!.Errors;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string json) => _client.SendAsync(
        new(method, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") }, Token);
}
