using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Authentication.Tests;

public sealed class TwoFactorTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Password_And_Authenticator_Are_Required_And_The_Pending_Cookie_Is_Consumed()
    {
        await using var app = await AuthApp.StartAsync();
        var key = await EnrollAsync(app);
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await CompleteAsync(client, GetCode(key))).StatusCode);
        var pending = await client.LoginAsync(remember: true);
        Assert.Equal(HttpStatusCode.Accepted, pending.StatusCode);
        var ticket = Assert.Single(pending.Headers.GetValues("Set-Cookie")).Split(';')[0];
        Assert.StartsWith(".AspNetCore.Ztrata.TwoFactor=", ticket);
        Assert.Equal("nobody", await client.WhoAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/security", Token)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await CompleteAsync(client, "invalid")).StatusCode);
        var signedIn = await CompleteAsync(client, GetCode(key));
        Assert.Equal(HttpStatusCode.NoContent, signedIn.StatusCode);
        Assert.Contains(signedIn.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal) && cookie.Contains("expires="));
        Assert.Equal("ada@example.com", await client.WhoAsync());

        using var replay = app.CreateClient();
        replay.DefaultRequestHeaders.Add("Cookie", ticket);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CompleteAsync(replay, GetCode(key))).StatusCode);
    }

    [Fact]
    public async Task Recovery_Codes_Are_Single_Use_And_Replaceable()
    {
        await using var app = await AuthApp.StartAsync();
        await EnrollAsync(app);
        var initial = await ChangeRecoveryCodesAsync(app, regenerate: false);
        Assert.Equal(8, initial.Length);

        using var first = app.CreateClient();
        Assert.Equal(HttpStatusCode.Accepted, (await first.LoginAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(first, recoveryCode: initial[0])).StatusCode);
        var remaining = await ChangeRecoveryCodesAsync(app, regenerate: false);
        Assert.DoesNotContain(initial[0], remaining);

        using var second = app.CreateClient();
        Assert.Equal(HttpStatusCode.Accepted, (await second.LoginAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CompleteAsync(second, recoveryCode: initial[0])).StatusCode);
        var replacement = await ChangeRecoveryCodesAsync(app, regenerate: true);
        Assert.Empty(initial.Intersect(replacement));
        Assert.Equal(HttpStatusCode.Unauthorized, (await CompleteAsync(second, recoveryCode: initial[1])).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await second.LoginAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CompleteAsync(second, recoveryCode: initial[1])).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(second, recoveryCode: replacement[0])).StatusCode);
    }

    [Fact]
    public async Task An_Expired_Challenge_Needs_The_Password_Again()
    {
        var clock = new Clock();
        await using var app = await AuthApp.StartAsync(addServices: services => services.AddSingleton<TimeProvider>(clock));
        var key = await EnrollAsync(app);
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Accepted, (await client.LoginAsync()).StatusCode);

        clock.Ahead += TimeSpan.FromMinutes(6);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CompleteAsync(client, GetCode(key))).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await client.LoginAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(client, GetCode(key))).StatusCode);
    }

    private static async Task<string> EnrollAsync(AuthApp app)
    {
        var user = await app.AddUserAsync();
        await using var scope = app.Services.CreateAsyncScope();
        var factors = scope.ServiceProvider.GetRequiredService<ITwoFactors<User>>();
        Assert.True((await factors.BeginSetupAsync(user)).Succeeded);
        Assert.False(await factors.IsEnabledAsync(user));
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);

        Assert.False((await factors.ConfirmAsync(user, "invalid")).Succeeded);
        var key = Assert.IsType<string>(await factors.GetSetupKeyAsync(user));
        Assert.True((await factors.ConfirmAsync(user, GetCode(key))).Succeeded);
        Assert.Null(await factors.GetSetupKeyAsync(user));
        return key;
    }

    private static async Task<string[]> ChangeRecoveryCodesAsync(AuthApp app, bool regenerate)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var user = Assert.IsType<User>(await scope.ServiceProvider.GetRequiredService<UserManager<User>>()
            .FindByEmailAsync("ada@example.com"));
        var factors = scope.ServiceProvider.GetRequiredService<ITwoFactors<User>>();
        if (regenerate)
        {
            Assert.True((await factors.RegenerateRecoveryCodesAsync(user)).Succeeded);
        }

        return Assert.IsType<string[]>(await factors.GetRecoveryCodesAsync(user));
    }

    private static Task<HttpResponseMessage> CompleteAsync(HttpClient client, string? authenticatorCode = null, string? recoveryCode = null) =>
        client.PostAsJsonAsync("/twofactorlogin", new { authenticatorCode, recoveryCode }, Token);

    private static string GetCode(string key)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var secret = new byte[key.Length * 5 / 8];
        var bits = 0;
        var buffer = 0;
        var index = 0;
        foreach (var symbol in key)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(symbol);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                secret[index++] = (byte)(buffer >> bits);
            }
        }

        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var digest = HMACSHA1.HashData(secret, counter);
        var offset = digest[^1] & 0x0f;
        var code = (BinaryPrimitives.ReadInt32BigEndian(digest.AsSpan(offset)) & int.MaxValue) % 1_000_000;
        return code.ToString("D6", CultureInfo.InvariantCulture);
    }
}
