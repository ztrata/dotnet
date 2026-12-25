using System.Net;
using System.Net.Http.Json;
using Kitchen.Models;
using Kitchen.Routes.Users;
using Kitchen.Routes.Users.Posts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Ztrata.Runtime.Tests;

public class KitchenTests(KitchenTests.App app) : IClassFixture<KitchenTests.App>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Home_Page_Responds()
    {
        using var client = app.CreateClient();

        Assert.Equal("Hello from Ztrata", await client.GetStringAsync("/", Token));
    }

    [Fact]
    public async Task Users_Can_Be_Created_Found_And_Deleted()
    {
        using var client = app.CreateClient();

        var created = await client.PostAsJsonAsync("/users", new CreateUser("Ada"), Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location;

        var user = await client.GetFromJsonAsync<User>(url, Token);
        Assert.Equal("Ada", user!.Name);
        Assert.Contains(await GetUsersAsync(client), found => found.Id == user.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url, Token)).StatusCode);
        Assert.DoesNotContain(await GetUsersAsync(client), found => found.Id == user.Id);
    }

    [Fact]
    public async Task Users_Need_A_Name()
    {
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/users", new CreateUser(""), Token)).StatusCode);
    }

    [Fact]
    public async Task Posts_Can_Be_Created_Found_And_Deleted()
    {
        using var client = app.CreateClient();
        var author = await CreateUserAsync(client, "Ada");

        var created = await client.PostAsJsonAsync($"{author}/posts", new CreatePost("Hello", "First post"), Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location;

        var post = await client.GetFromJsonAsync<Post>(url, Token);
        Assert.Equal(("Hello", "First post"), (post!.Title, post.Body));
        Assert.Equal(post.Id, Assert.Single(await GetPostsAsync(client, author)).Id);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url, Token)).StatusCode);
        Assert.Empty(await GetPostsAsync(client, author));
    }

    [Fact]
    public async Task Posts_Are_Only_Found_Under_Their_Own_User()
    {
        using var client = app.CreateClient();
        var author = await CreateUserAsync(client, "Ada");
        var other = await CreateUserAsync(client, "Grace");

        var created = await client.PostAsJsonAsync($"{author}/posts", new CreatePost("Hello", "First post"), Token);
        var post = await created.Content.ReadFromJsonAsync<Post>(Token);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{author}/posts/{post!.Id}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{other}/posts/{post.Id}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{other}/posts/{post.Id}", Token)).StatusCode);
        Assert.Empty(await GetPostsAsync(client, other));
    }

    [Fact]
    public async Task Posts_Need_A_Title_And_A_User()
    {
        using var client = app.CreateClient();
        var author = await CreateUserAsync(client, "Ada");

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{author}/posts", new CreatePost("", "Body"), Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/users/999/posts", new CreatePost("Hello", "Body"), Token)).StatusCode);
    }

    /// <summary>Creates a user and returns its URL.</summary>
    private static async Task<Uri> CreateUserAsync(HttpClient client, string name)
    {
        var created = await client.PostAsJsonAsync("/users", new CreateUser(name), Token);
        return created.Headers.Location!;
    }

    private static async Task<List<Post>> GetPostsAsync(HttpClient client, Uri user) =>
        (await client.GetFromJsonAsync<List<Post>>($"{user}/posts", Token))!;

    private static async Task<List<User>> GetUsersAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<User>>("/users", Token))!;

    /// <summary>Runs the sample with a database in memory, rather than its usual file.</summary>
    public sealed class App : WebApplicationFactory<Program>
    {
        private readonly string _connectionString = $"Data Source=kitchen-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        private readonly SqliteConnection _connection;

        public App()
        {
            // The database lasts for as long as a connection to it is open.
            _connection = new SqliteConnection(_connectionString);
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ConnectionStrings:Kitchen", _connectionString);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }
}
