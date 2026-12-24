using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Data.Tests;

public sealed class RouteBindingTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly User _user = new() { Name = "Ada", Posts = { new Post { Title = "Hello" } } };
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Token);
        _app = CreateApp(services => services.AddZtrataData<TestDb>(options => options.UseSqlite(_connection)));
        await using (var scope = _app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestDb>();
            await db.Database.EnsureCreatedAsync(Token);
            await _user.SaveAsync(db, Token);
        }

        await _app.StartAsync(Token);
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Models_Are_Loaded_By_Key()
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"/users/{_user.Id}", Token);

        Assert.Equal("Ada", json.GetProperty("name").GetString());
        Assert.EndsWith("Z", json.GetProperty("createdAt").GetString());
        Assert.False(json.TryGetProperty("isForceDeleting", out _));
    }

    [Theory]
    [InlineData("/users/999")]
    [InlineData("/users/abc")]
    public async Task Unknown_Models_Return_404(string url) =>
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url, Token)).StatusCode);

    [Fact]
    public async Task Unknown_Models_Return_404_Before_The_Body_Is_Read()
    {
        var response = await _client.PutAsync("/users/999", new StringContent("not json"), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("'user' was not found.", await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task Bound_Models_Can_Be_Changed_And_Saved()
    {
        (await _client.PutAsJsonAsync($"/users/{_user.Id}", new { name = "Grace" }, Token)).EnsureSuccessStatusCode();

        Assert.Contains("Grace", await _client.GetStringAsync($"/users/{_user.Id}", Token));
    }

    [Fact]
    public async Task Soft_Deleted_Models_Return_404()
    {
        (await _client.DeleteAsync($"/users/{_user.Id}", Token)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/users/{_user.Id}", Token)).StatusCode);
    }

    [Fact]
    public async Task Optional_Models_Are_Null_When_Unknown()
    {
        Assert.Equal("Hello", await _client.GetStringAsync($"/posts/{_user.Posts[0].Id}", Token));
        Assert.Equal("none", await _client.GetStringAsync($"/posts/{Guid.NewGuid()}", Token));
    }

    [Fact]
    public async Task Explains_When_No_Context_Has_The_Model()
    {
        await using var app = CreateApp(services => services.AddDbContext<TestDb>(options => options.UseSqlite(_connection)));
        await app.StartAsync(Token);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => app.GetTestClient().GetAsync("/users/1", Token));
        Assert.Contains("AddZtrataData", exception.Message);
    }

    private static WebApplication CreateApp(Action<IServiceCollection> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.AddZtrata();
        configure(builder.Services);

        var app = builder.Build();
        app.UseZtrata();
        return app;
    }
}
