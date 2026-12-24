using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Data.Tests;

public sealed class ScopedBindingTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly User _ada = new() { Name = "Ada", Posts = { new Post { Title = "Hello", Tags = { new Tag { Name = "news" } } } } };
    private readonly User _grace = new() { Name = "Grace", Posts = { new Post { Title = "Bye", Tags = { new Tag { Name = "old" } } } } };
    private readonly Note _note = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Post Hello => _ada.Posts[0];

    private Post Bye => _grace.Posts[0];

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(Token);
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.AddZtrata();
        builder.Services.AddZtrataData<TestDb>(options => options.UseSqlite(_connection));
        _app = builder.Build();
        _app.UseZtrata();

        await using (var scope = _app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestDb>();
            await db.Database.EnsureCreatedAsync(Token);
            db.AddRange(_ada, _grace, _note);
            await db.SaveChangesAsync(Token);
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
    public async Task Models_Must_Belong_To_The_One_Before_Them()
    {
        Assert.Equal("Ada: Hello", await _client.GetStringAsync($"/users/{_ada.Id}/posts/{Hello.Id}", Token));
        await AssertNotFound($"/users/{_ada.Id}/posts/{Bye.Id}");
    }

    [Fact]
    public async Task Optional_Models_Are_Null_When_They_Belong_To_Another()
    {
        Assert.Equal("Ada: Hello", await Delete(_ada.Id, Hello));
        Assert.Equal("Ada: none", await Delete(_ada.Id, Bye));

        // Without a user there is nothing the post could belong to.
        Assert.Equal("none: none", await Delete(999, Hello));
    }

    [Fact]
    public async Task Many_To_Many_Relationships_Are_Checked()
    {
        Assert.Equal("news", await _client.GetStringAsync($"/posts/{Hello.Id}/tags/{Hello.Tags[0].Id}", Token));
        await AssertNotFound($"/posts/{Hello.Id}/tags/{Bye.Tags[0].Id}");
    }

    [Fact]
    public async Task The_First_Model_Can_Hold_The_Foreign_Key()
    {
        Assert.Equal("Ada", await _client.GetStringAsync($"/posts/{Hello.Id}/author/{_ada.Id}", Token));
        await AssertNotFound($"/posts/{Hello.Id}/author/{_grace.Id}");
    }

    [Fact]
    public async Task Models_That_Cannot_Be_Checked_Are_Refused()
    {
        var unrelated = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _client.GetAsync($"/notes/{_note.Id}/posts/{Hello.Id}", Token));
        Assert.Contains("not related", unrelated.Message);

        var ambiguous = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _client.GetAsync($"/users/{_ada.Id}/notes/{_note.Id}", Token));
        Assert.Contains("more than one way", ambiguous.Message);
    }

    [Fact]
    public async Task Unscoped_Models_Are_Not_Checked() =>
        Assert.Equal("Hello", await _client.GetStringAsync($"/notes/{_note.Id}/any/{Hello.Id}", Token));

    private async Task AssertNotFound(string url) =>
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url, Token)).StatusCode);

    private async Task<string> Delete(int user, Post post)
    {
        var response = await _client.DeleteAsync($"/users/{user}/posts/{post.Id}", Token);
        return await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync(Token);
    }
}
