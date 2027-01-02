using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Data;

namespace Ztrata.Authentication.Tests;

public sealed class PasskeyTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Users_Add_A_Passkey_And_Sign_In_Without_A_Password()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = new SoftwareAuthenticator();
        using var client = await SignInAsync(app);

        Assert.Equal(HttpStatusCode.NoContent, (await device.AddAsync(client, " Laptop ")).StatusCode);
        var added = Assert.Single(await ListAsync(client));
        Assert.Equal("Laptop", added.Name);
        Assert.Null(added.LastUsedAt);

        using var elsewhere = app.CreateClient();
        var response = await device.SignInAsync(elsewhere);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("ada@example.com", await elsewhere.WhoAsync());
        Assert.NotNull(Assert.Single(await ListAsync(elsewhere)).LastUsedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Users_Can_Be_Remembered(bool remember)
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);
        using var client = app.CreateClient();

        var cookies = (await device.SignInAsync(client, remember)).Headers.GetValues("Set-Cookie");
        var cookie = Assert.Single(cookies, static cookie => cookie.StartsWith(".AspNetCore.Identity", StringComparison.Ordinal));
        Assert.Equal(remember, cookie.Contains("expires=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Several_Passkeys_Can_Be_Named_And_Removed()
    {
        await using var app = await AuthApp.StartAsync();
        using var laptop = new SoftwareAuthenticator();
        using var phone = new SoftwareAuthenticator();
        using var client = await SignInAsync(app);
        await laptop.AddAsync(client, "Laptop");
        await phone.AddAsync(client, "Phone");
        var passkeys = await ListAsync(client);
        Assert.Equal(["Laptop", "Phone"], passkeys.Select(static passkey => passkey.Name));

        (await client.PutAsJsonAsync($"/passkeys/{passkeys[1].Id}", new { name = "Old phone" }, Token)).EnsureSuccessStatusCode();
        (await client.DeleteAsync($"/passkeys/{passkeys[0].Id}", Token)).EnsureSuccessStatusCode();

        Assert.Equal("Old phone", Assert.Single(await ListAsync(client)).Name);
        using var elsewhere = app.CreateClient();
        await AssertErrorAsync("passkey", await laptop.SignInAsync(elsewhere));
        Assert.Equal(HttpStatusCode.NoContent, (await phone.SignInAsync(elsewhere)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task Names_Are_Checked(string? name)
    {
        await using var app = await AuthApp.StartAsync();
        using var device = new SoftwareAuthenticator();
        using var client = await SignInAsync(app);

        await AssertErrorAsync("name", await device.AddAsync(client, name ?? new string('x', 101)));
        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task Users_Cannot_Change_The_Passkeys_Of_Others()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);
        using var ada = await SignInAsync(app);
        var id = Assert.Single(await ListAsync(ada)).Id;
        await app.AddUserAsync("eve@example.com");
        using var eve = app.CreateClient();
        await eve.LoginAsync("eve@example.com");

        await AssertErrorAsync("name", await eve.PutAsJsonAsync($"/passkeys/{id}", new { name = "Eve's" }, Token));
        await eve.DeleteAsync($"/passkeys/{id}", Token);

        Assert.Empty(await ListAsync(eve));
        Assert.Equal("Laptop", Assert.Single(await ListAsync(ada)).Name);

        // It also doesn't confirm that Eve is who she says.
        await AssertErrorAsync("passkey", await device.ConfirmAsync(eve));
    }

    [Fact]
    public async Task The_Only_Way_To_Sign_In_Cannot_Be_Removed()
    {
        await using var app = await AuthApp.StartAsync();
        using var laptop = new SoftwareAuthenticator();
        using var phone = new SoftwareAuthenticator();
        using var client = await SignInAsync(app);
        await laptop.AddAsync(client);
        await phone.AddAsync(client);
        await app.UseAsync<UserManager<User>>(async users =>
            Assert.True((await users.RemovePasswordAsync((await users.FindByEmailAsync("ada@example.com"))!)).Succeeded));
        await phone.SignInAsync(client);

        // At the same time, neither would be the last one.
        var passkeys = await ListAsync(client);
        await Task.WhenAll(passkeys.Select(passkey => client.DeleteAsync($"/passkeys/{passkey.Id}", Token)));
        var left = Assert.Single(await ListAsync(client));

        await AssertErrorAsync("passkey", await client.DeleteAsync($"/passkeys/{left.Id}", Token));
        Assert.Single(await ListAsync(client));
    }

    [Fact]
    public async Task The_Last_Passkey_Of_A_User_With_A_Password_Can_Be_Removed()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);
        using var client = await SignInAsync(app);

        (await client.DeleteAsync($"/passkeys/{Assert.Single(await ListAsync(client)).Id}", Token)).EnsureSuccessStatusCode();
        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task A_Challenge_Only_Works_Once_And_In_The_Same_Browser()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);
        using var client = app.CreateClient();
        using var other = app.CreateClient();
        var credential = device.Sign(await SoftwareAuthenticator.GetOptionsAsync(client, "/passkeylogin/options"));

        await AssertErrorAsync("passkey", await SendAsync(other));
        await SoftwareAuthenticator.GetOptionsAsync(other, "/passkeylogin/options");
        await AssertErrorAsync("passkey", await SendAsync(other));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client)).StatusCode);
        await AssertErrorAsync("passkey", await SendAsync(client));

        Task<HttpResponseMessage> SendAsync(HttpClient from) =>
            device.SendAsync(from, HttpMethod.Post, "/passkeylogin", new { credential });
    }

    [Fact]
    public async Task Challenges_Expire()
    {
        var clock = new Clock();
        await using var app = await AuthApp.StartAsync(addServices: services => services.AddSingleton<TimeProvider>(clock));
        using var device = await AddDeviceAsync(app);
        using var client = app.CreateClient();
        var credential = device.Sign(await SoftwareAuthenticator.GetOptionsAsync(client, "/passkeylogin/options"));

        clock.Ahead += TimeSpan.FromMinutes(6);
        await AssertErrorAsync("passkey", await device.SendAsync(client, HttpMethod.Post, "/passkeylogin", new { credential }));
    }

    [Fact]
    public async Task A_Challenge_For_One_User_Does_Not_Add_A_Passkey_To_Another()
    {
        await using var app = await AuthApp.StartAsync();
        await app.AddUserAsync("eve@example.com");
        using var device = new SoftwareAuthenticator();
        using var client = await SignInAsync(app);
        var credential = device.Create(await SoftwareAuthenticator.GetOptionsAsync(client, "/passkeys/options"));

        await client.LoginAsync("eve@example.com");
        await AssertErrorAsync("passkey", await device.SendAsync(client, HttpMethod.Post, "/passkeys", new { name = "Laptop", credential }));
        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task Passkeys_From_Other_Sites_Copies_And_Unverified_Users_Are_Refused()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = new SoftwareAuthenticator { SignCount = 5 };
        using var client = await SignInAsync(app);
        (await device.AddAsync(client)).EnsureSuccessStatusCode();
        using var elsewhere = app.CreateClient();

        device.Origin = "https://evil.example";
        await AssertErrorAsync("passkey", await device.SignInAsync(elsewhere));
        device.Origin = "http://localhost";

        device.VerifiesUser = false;
        await AssertErrorAsync("passkey", await device.SignInAsync(elsewhere));
        device.VerifiesUser = true;

        Assert.Equal(HttpStatusCode.NoContent, (await device.SignInAsync(elsewhere)).StatusCode);

        // A copy doesn't know how often the original was used.
        device.SignCount = 5;
        await AssertErrorAsync("passkey", await device.SignInAsync(elsewhere));
    }

    [Theory]
    [InlineData("""{ "name": "Laptop" }""")]
    [InlineData("""{ "name": "Laptop", "credential": null }""")]
    [InlineData("""{ "name": "Laptop", "credential": "text" }""")]
    [InlineData("""{ "name": "Laptop", "credential": { "id": 1 } }""")]
    public async Task Credentials_That_Make_No_Sense_Are_Refused(string body)
    {
        await using var app = await AuthApp.StartAsync();
        using var client = await SignInAsync(app);

        await SoftwareAuthenticator.GetOptionsAsync(client, "/passkeys/options");
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync("/passkeys")).StatusCode);
        await SoftwareAuthenticator.GetOptionsAsync(client, "/passkeylogin/options");
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync("/passkeylogin")).StatusCode);

        Task<HttpResponseMessage> SendAsync(string url) =>
            client.PostAsync(url, new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Token);
    }

    [Fact]
    public async Task Locked_And_Deleted_Users_Cannot_Sign_In()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);
        using var client = app.CreateClient();

        await app.UseAsync<UserManager<User>>(async users =>
        {
            var user = (await users.FindByEmailAsync("ada@example.com"))!;
            await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddDays(1));
        });
        await AssertErrorAsync("passkey", await device.SignInAsync(client));

        await app.UseAsync<UserManager<User>>(async users =>
        {
            var user = (await users.FindByEmailAsync("ada@example.com"))!;
            await users.SetLockoutEndDateAsync(user, null);
            await users.DeleteAsync(user);
        });
        await AssertErrorAsync("passkey", await device.SignInAsync(client));
        Assert.Equal("nobody", await client.WhoAsync());
    }

    [Fact]
    public async Task Passkeys_Are_Deleted_With_Their_User()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);

        await app.UseAsync<TestDb>(async db =>
        {
            await (await db.Users.SingleAsync(Token)).ForceDeleteAsync(db, Token);
            Assert.Equal(0, await db.Passkeys.CountAsync(Token));
        });
    }

    [Fact]
    public async Task Attempts_Are_Rate_Limited()
    {
        // The test server has no addresses, so one is set as a proxy would.
        await using var app = await AuthApp.StartAsync(
            static options => options.UseAuthentication<User>(static auth => auth.AttemptsPerMinute = 2),
            static services => services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, AddressFilter>());
        using var device = new SoftwareAuthenticator();
        using var client = app.CreateClient();

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await device.SignInAsync(client)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await device.SignInAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Private_Fields_Are_Not_In_The_Json_Of_A_Passkey()
    {
        await using var app = await AuthApp.StartAsync();
        using var device = await AddDeviceAsync(app);

        await app.UseAsync<TestDb>(async db =>
        {
            var json = JsonSerializer.SerializeToElement(await db.Passkeys.Include("User").SingleAsync(Token));
            Assert.Equal(
                ["CreatedAt", "Id", "LastUsedAt", "Name", "UpdatedAt"],
                json.EnumerateObject().Select(static property => property.Name).Order());
        });
    }

    [Fact]
    public async Task A_Context_Without_Passkeys_Says_What_To_Add()
    {
        await using var app = await AuthApp.StartAsync(static options => options.UseAuthentication<Staff, StaffId>());

        await app.UseAsync<UserManager<Staff>>(async users =>
        {
            var staff = new Staff { Id = new(Guid.NewGuid()), Email = "ada@example.com" };
            Assert.True((await users.CreateAsync(staff, AuthApp.Password)).Succeeded);
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => users.GetPasskeysAsync(staff));
            Assert.Contains("DbSet<Passkey<Staff, StaffId>>", error.Message);
        });
    }

    private static async Task<HttpClient> SignInAsync(AuthApp app)
    {
        await app.UseAsync<TestDb>(async db =>
        {
            if (!await db.Users.AnyAsync(static user => user.Email == "ada@example.com", Token))
            {
                await app.AddUserAsync();
            }
        });
        var client = app.CreateClient();
        (await client.LoginAsync()).EnsureSuccessStatusCode();
        return client;
    }

    private static async Task<SoftwareAuthenticator> AddDeviceAsync(AuthApp app)
    {
        var device = new SoftwareAuthenticator();
        using var client = await SignInAsync(app);
        (await device.AddAsync(client)).EnsureSuccessStatusCode();
        return device;
    }

    private static async Task<PasskeyDetails[]> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PasskeyDetails[]>("/passkeys", Token))!;

    private static async Task AssertErrorAsync(string field, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("errors");
        Assert.Equal(field, Assert.Single(errors.EnumerateObject()).Name);
    }

    private sealed class AddressFilter : Microsoft.AspNetCore.Hosting.IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(static (context, next) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Loopback;
                return next(context);
            });
            next(app);
        };
    }
}
