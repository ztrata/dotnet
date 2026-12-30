using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Authentication.Testing;
using Ztrata.Data;

namespace Ztrata.Authentication.Tests;

public sealed class SignInTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Users_Register_Sign_Out_And_Sign_In()
    {
        await using var app = await AuthApp.StartAsync();
        using var client = app.CreateClient();

        var registered = await client.PostAsJsonAsync("/register", new { name = "Ada", email = "Ada@example.com", password = AuthApp.Password }, Token);
        Assert.Equal(HttpStatusCode.NoContent, registered.StatusCode);
        Assert.Equal("Ada@example.com", await client.WhoAsync());

        await client.PostAsync("/logout", null, Token);
        Assert.Equal("nobody", await client.WhoAsync());

        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync("ADA@example.com")).StatusCode);
        Assert.Equal("Ada@example.com", await client.WhoAsync());
    }

    [Fact]
    public async Task Registration_Explains_What_Is_Wrong()
    {
        await using var app = await AuthApp.StartAsync();
        await app.AddUserAsync();
        using var client = app.CreateClient();

        await AssertErrorAsync("email", new { name = "Eve", email = "ADA@example.com", password = AuthApp.Password });
        await AssertErrorAsync("email", new { name = "Eve", email = "eve@example.com,ada@example.com", password = AuthApp.Password });
        await AssertErrorAsync("password", new { name = "Eve", email = "eve@example.com", password = "short" });
        Assert.Equal("nobody", await client.WhoAsync());

        async Task AssertErrorAsync(string field, object body)
        {
            var response = await client.PostAsJsonAsync("/register", body, Token);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("errors");
            Assert.Equal(field, Assert.Single(errors.EnumerateObject()).Name);
        }
    }

    [Fact]
    public async Task Unknown_Emails_Wrong_Passwords_And_Locked_Accounts_Look_The_Same()
    {
        var hasher = new CountingHasher();
        await using var app = await AuthApp.StartAsync(addServices: services => services.AddSingleton<IPasswordHasher<User>>(hasher));
        await app.AddUserAsync();
        using var client = app.CreateClient();

        var wrong = await ReadAsync(await client.LoginAsync(password: "wrong"));
        Assert.Equal(wrong, await ReadAsync(await client.LoginAsync("eve@example.com")));
        for (var i = 0; i < 4; i++)
        {
            await client.LoginAsync(password: "wrong");
        }

        // The password is right, but the account is locked by now.
        Assert.Equal(wrong, await ReadAsync(await client.LoginAsync()));
        Assert.Equal("nobody", await client.WhoAsync());

        // Each attempt has checked exactly one password, so they take about as long.
        Assert.Equal(7, hasher.Checked.Count);

        async Task<string> ReadAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
            return body.GetProperty("errors").GetRawText();
        }
    }

    [Fact]
    public async Task Locked_Accounts_Work_Again_After_A_While()
    {
        await using var app = await AuthApp.StartAsync(
            addServices: static services => services.PostConfigure<IdentityOptions>(static identity =>
            {
                identity.Lockout.MaxFailedAccessAttempts = 1;
                identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromSeconds(1);
            }));
        await app.AddUserAsync();
        using var client = app.CreateClient();

        await client.LoginAsync(password: "wrong");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.LoginAsync()).StatusCode);

        await Task.Delay(1100, Token);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task Wrong_Passwords_At_The_Same_Time_All_Count()
    {
        await using var app = await AuthApp.StartAsync();
        var user = await app.AddUserAsync();
        using var client = app.CreateClient();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => client.LoginAsync(password: "wrong")));

        await app.UseAsync<UserManager<User>>(async users =>
            Assert.True(await users.IsLockedOutAsync((await users.FindByEmailAsync(user.Email))!)));
    }

    [Theory]
    [InlineData("ada@example.com")]
    [InlineData("nobody@example.com")]
    public async Task Attempts_Are_Rate_Limited_Even_For_Unknown_Emails(string email)
    {
        await using var app = await AuthApp.StartAsync(static options => options.UseAuthentication<User>(static auth => auth.AttemptsPerMinute = 2));
        await app.AddUserAsync();
        using var client = app.CreateClient();

        await client.LoginAsync(email, "wrong");
        await client.LoginAsync(email.ToUpperInvariant(), "wrong");
        var response = await client.LoginAsync(email);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(1), response.Headers.RetryAfter?.Delta);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.LoginAsync("other@example.com")).StatusCode);
    }

    [Fact]
    public void Attempts_Are_Limited_For_Each_Network()
    {
        using var limiter = new AttemptLimiter(Microsoft.Extensions.Options.Options.Create(new AuthOptions { AttemptsPerMinute = 1 }));

        Assert.True(limiter.TryStart(IPAddress.Parse("2001:db8::1"), "A"));
        Assert.False(limiter.TryStart(IPAddress.Parse("2001:db8::2"), "B"));
        Assert.True(limiter.TryStart(IPAddress.Parse("2001:db8:0:1::1"), "C"));
        Assert.True(limiter.TryStart(IPAddress.Parse("10.0.0.1"), "D"));
        Assert.False(limiter.TryStart(IPAddress.Parse("::ffff:10.0.0.1"), "E"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Users_Can_Be_Remembered(bool remember)
    {
        await using var app = await AuthApp.StartAsync(environment: "Production");
        await app.AddUserAsync();
        using var client = app.CreateClient();

        var cookie = Assert.Single((await client.LoginAsync(remember: remember)).Headers.GetValues("Set-Cookie"));
        Assert.Equal(remember, cookie.Contains("expires=", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Changing_The_Password_Signs_The_User_Out_Everywhere_Else()
    {
        await using var app = await AuthApp.StartAsync();
        await app.AddUserAsync();
        using var here = app.CreateClient();
        using var elsewhere = app.CreateClient();
        await here.LoginAsync(remember: true);
        await elsewhere.LoginAsync();

        var wrong = await here.PutAsJsonAsync("/password", new { current = "wrong", @new = "a new password" }, Token);
        Assert.Contains("\"currentPassword\"", await wrong.Content.ReadAsStringAsync(Token));
        var invalid = await here.PutAsJsonAsync("/password", new { current = AuthApp.Password, @new = "short" }, Token);
        Assert.Contains("\"newPassword\"", await invalid.Content.ReadAsStringAsync(Token));
        Assert.Equal("ada@example.com", await elsewhere.WhoAsync());

        var changed = await here.PutAsJsonAsync("/password", new { current = AuthApp.Password, @new = "a new password" }, Token);
        Assert.Contains("expires=", Assert.Single(changed.EnsureSuccessStatusCode().Headers.GetValues("Set-Cookie")));

        Assert.Equal("ada@example.com", await here.WhoAsync());
        Assert.Equal("nobody", await elsewhere.WhoAsync());
        Assert.Equal(HttpStatusCode.OK, (await elsewhere.LoginAsync(password: "a new password")).StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deleted_Users_Are_Signed_Out_At_Once(bool softly)
    {
        await using var app = await AuthApp.StartAsync();
        var user = await app.AddUserAsync();
        using var client = app.CreateClient();
        await client.LoginAsync();

        await app.UseAsync<TestDb>(db => softly ? user.DeleteAsync(db, Token) : user.ForceDeleteAsync(db, Token));

        Assert.Equal("nobody", await client.WhoAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/dashboard", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task Private_Fields_Are_Not_In_Responses()
    {
        await using var app = await AuthApp.StartAsync();
        await app.AddUserAsync();
        using var client = app.CreateClient();
        await client.LoginAsync();

        var json = await client.GetFromJsonAsync<JsonElement>("/dashboard", Token);
        Assert.Equal(
            ["createdAt", "deletedAt", "email", "emailConfirmed", "id", "name", "updatedAt"],
            json.EnumerateObject().Select(static property => property.Name).Order());
    }

    [Theory]
    [InlineData("GET", "/dashboard?a=1", "text/html", false, 302, "http://localhost/login?ReturnUrl=%2Fdashboard%3Fa%3D1")]
    [InlineData("GET", "/dashboard", "text/html", true, 302, "http://localhost/login?ReturnUrl=%2Fdashboard")]
    [InlineData("PUT", "/password", "text/html", true, 303, "/login")]
    [InlineData("GET", "/dashboard", "application/json", false, 401, null)]
    [InlineData("PUT", "/password", "*/*", false, 401, null)]
    public async Task Pages_Redirect_To_The_Login_Page_And_Other_Requests_Get_A_401(
        string method, string url, string accept, bool isInertia, int status, string? location)
    {
        await using var app = await AuthApp.StartAsync(static options => options.UseAuthentication<User>().UseInertia(static inertia =>
        {
            inertia.Vite.DevServer = null;
            inertia.Version = "1";
        }));
        using var client = app.CreateClient();

        // Not JSON, which isn't mentioned to someone who isn't signed in.
        using var request = new HttpRequestMessage(new(method), url) { Content = method == "PUT" ? new StringContent("x") : null };
        request.Headers.Add("Accept", accept);
        if (isInertia)
        {
            request.Headers.Add("X-Inertia", "true");
            request.Headers.Add("X-Inertia-Version", "1");
        }

        var response = await client.SendAsync(request, Token);
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(location, response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Tests_Can_Sign_A_User_In()
    {
        await using var app = await AuthApp.StartAsync();
        using var client = app.CreateClient();
        await client.SignInAsync(app.Services, await app.AddUserAsync());

        Assert.Equal("ada@example.com", await client.WhoAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/dashboard", Token)).StatusCode);

        await client.SignInAsync(app.Services, await app.AddUserAsync("bob@example.com"));
        Assert.Equal("bob@example.com", await client.WhoAsync());
    }
}
