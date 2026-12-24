using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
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
    public void Scoped_Service_Is_Shared_Within_A_Scope_Only()
    {
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();

        var greeter = first.ServiceProvider.GetRequiredService<IGreeter>();

        Assert.Same(greeter, first.ServiceProvider.GetRequiredService<Greeter>());
        Assert.NotSame(greeter, second.ServiceProvider.GetRequiredService<IGreeter>());
    }
}
