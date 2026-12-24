using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Kitchen.Routes.Users;
using Ztrata.Kitchen.Services;

namespace Ztrata.Runtime.Tests;

public class KitchenTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Endpoint_Uses_An_Auto_Registered_Service()
    {
        using var client = factory.CreateClient();

        Assert.Equal("Hello from Ztrata", await client.GetStringAsync("/", Token));
    }

    [Fact]
    public async Task Users_Can_Be_Created_Found_And_Deleted()
    {
        using var client = factory.CreateClient();

        var created = await client.PostAsJsonAsync("/users", new CreateUser("Ada"), Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location;

        var user = await client.GetFromJsonAsync<User>(url, Token);
        Assert.Equal("Ada", user!.Name);
        Assert.Equal<User>([user], (await client.GetFromJsonAsync<List<User>>("/users?search=ad", Token))!);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url, Token)).StatusCode);
    }

    [Fact]
    public async Task Users_Need_A_Name()
    {
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/users", new CreateUser(""), Token)).StatusCode);
    }

    [Fact]
    public async Task Creating_A_User_Sends_A_Welcome_Email_In_The_Background()
    {
        var mailer = new FakeMailer();
        await using var app = factory.WithWebHostBuilder(host =>
            host.ConfigureTestServices(services => services.AddSingleton<IMailer>(mailer)));
        using var client = app.CreateClient();

        await client.PostAsJsonAsync("/users", new CreateUser("Grace"), Token);

        Assert.Equal(("Grace", "Welcome, Grace!"), await mailer.Sent.Task.WaitAsync(TimeSpan.FromSeconds(30), Token));
    }

    private sealed class FakeMailer : IMailer
    {
        public TaskCompletionSource<(string Recipient, string Message)> Sent { get; } = new();

        public Task SendAsync(string recipient, string message, CancellationToken cancellationToken)
        {
            Sent.TrySetResult((recipient, message));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public void Scoped_Service_Is_Shared_Within_A_Scope_Only()
    {
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();

        var greeter = first.ServiceProvider.GetRequiredService<IGreeter>();

        Assert.Same(greeter, first.ServiceProvider.GetRequiredService<Greeter>());
        Assert.NotSame(greeter, second.ServiceProvider.GetRequiredService<IGreeter>());
    }
}
