using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Authentication.Testing;

namespace Ztrata.Authentication.Tests;

public sealed class RecentLoginTests
{
    private readonly Clock _clock = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Users_Confirm_Their_Password_After_A_While()
    {
        await using var app = await StartAsync();
        await app.AddUserAsync();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(client));

        await client.LoginAsync(remember: true);
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(client));

        _clock.Ahead += TimeSpan.FromMinutes(16);
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusAsync(client));
        Assert.Equal(HttpStatusCode.BadRequest, (await ConfirmAsync(client, "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusAsync(client));

        var confirmed = await ConfirmAsync(client, AuthApp.Password);
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        Assert.Contains("expires=", Assert.Single(confirmed.Headers.GetValues("Set-Cookie")));
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(client));
    }

    [Fact]
    public async Task Users_Confirm_With_A_Passkey()
    {
        await using var app = await StartAsync();
        await app.AddUserAsync();
        using var device = new SoftwareAuthenticator();
        using var client = app.CreateClient();
        await client.LoginAsync();
        (await device.AddAsync(client)).EnsureSuccessStatusCode();

        _clock.Ahead += TimeSpan.FromMinutes(16);
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusAsync(client));
        Assert.Equal(HttpStatusCode.NoContent, (await device.ConfirmAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(client));
    }

    [Fact]
    public async Task Renewing_The_Cookie_Is_Not_A_Login()
    {
        await using var app = await StartAsync();
        await app.AddUserAsync();
        using var client = app.CreateClient();
        await client.LoginAsync();

        // Past half of the session, a request gets a new cookie.
        _clock.Ahead += TimeSpan.FromHours(13);
        var renewed = await client.GetAsync("/me", Token);
        Assert.True(renewed.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusAsync(client));
    }

    [Fact]
    public async Task Wrong_Passwords_Lock_The_Account()
    {
        await using var app = await StartAsync();
        await app.AddUserAsync();
        using var client = app.CreateClient();
        await client.LoginAsync();

        for (var i = 0; i < 5; i++)
        {
            await ConfirmAsync(client, "wrong");
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await ConfirmAsync(client, AuthApp.Password)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/security?a=1", "text/html", 303, "/confirm-password?ReturnUrl=%2Fsecurity%3Fa%3D1")]
    [InlineData("PUT", "/security", "text/html", 303, "/confirm-password")]
    [InlineData("GET", "/security", "application/json", 403, null)]
    public async Task Pages_Redirect_To_Confirm_And_Other_Requests_Get_A_403(
        string method, string url, string accept, int status, string? location)
    {
        await using var app = await StartAsync();
        using var client = app.CreateClient();
        await client.SignInAsync(app.Services, await app.AddUserAsync());
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(client));
        _clock.Ahead += TimeSpan.FromMinutes(16);

        using var request = new HttpRequestMessage(new(method), url);
        request.Headers.Add("Accept", accept);
        var response = await client.SendAsync(request, Token);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(location, response.Headers.Location?.OriginalString);
    }

    private Task<AuthApp> StartAsync() => AuthApp.StartAsync(addServices: services => services.AddSingleton<TimeProvider>(_clock));

    private static Task<HttpResponseMessage> ConfirmAsync(HttpClient client, string password) =>
        client.PostAsJsonAsync("/confirmlogin", new { password }, Token);

    private static async Task<HttpStatusCode> GetStatusAsync(HttpClient client) => (await client.GetAsync("/security", Token)).StatusCode;
}
