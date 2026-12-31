using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Mail;

namespace Ztrata.Authentication.Tests;

/// <summary>An app that records the emails it sends, with a user called Ada.</summary>
internal sealed partial class LinkApp : IAsyncDisposable
{
    public const string Email = "ada@example.com";
    public const string BaseUrl = "https://app.example.com/base/";

    private MailRecorder _mail = null!;

    public AuthApp App { get; private set; } = null!;

    public Clock Clock { get; } = new();

    public IReadOnlyList<RecordedMail> Sent => _mail.Sent;

    public IReadOnlyList<RecordedMail> Queued => _mail.Queued;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static async Task<LinkApp> StartAsync(
        Action<AuthOptions>? configure = null, Action<IServiceCollection>? addServices = null, bool confirmed = false)
    {
        var links = new LinkApp();
        links.App = await AuthApp.StartAsync(
            options => options.UseAuthentication<User>(configure).UseMail(static mail => mail.BaseUrl = new(BaseUrl)),
            services =>
            {
                services.AddSingleton<TimeProvider>(links.Clock);
                links._mail = services.FakeMail();
                addServices?.Invoke(services);
            });
        await links.App.AddUserAsync(Email, confirmed);
        return links;
    }

    public async Task<HttpClient> SignInAsync()
    {
        var client = App.CreateClient();
        (await client.LoginAsync(Email)).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Waits for the job that sends an email. Emails before the first <paramref name="skip"/> are ignored.</summary>
    public async Task<RecordedMail> WaitForMailAsync(int skip = 0)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        while (Sent.Count <= skip)
        {
            await Task.Delay(10, timeout.Token);
        }

        return Sent[skip];
    }

    public async Task<string> GetResetTokenAsync(HttpClient client)
    {
        var skip = Sent.Count;
        (await client.PostAsJsonAsync("/forgotpassword", new { email = Email }, Token)).EnsureSuccessStatusCode();
        return GetToken(await WaitForMailAsync(skip));
    }

    public async Task<string> GetConfirmationTokenAsync(HttpClient client)
    {
        var skip = Sent.Count;
        (await client.PostAsync("/email", null, Token)).EnsureSuccessStatusCode();
        return GetToken(await WaitForMailAsync(skip));
    }

    public async Task<string> GetChangeTokenAsync(HttpClient client, string email)
    {
        var skip = Sent.Count;
        (await client.PutAsJsonAsync("/email", new { email, password = AuthApp.Password }, Token)).EnsureSuccessStatusCode();
        return GetToken(await WaitForMailAsync(skip));
    }

    /// <summary>The user as they are in the database, whatever their email is by now.</summary>
    public async Task<User> GetUserAsync()
    {
        User user = null!;
        await App.UseAsync<UserManager<User>>(users =>
        {
            user = users.Users.OrderBy(static user => user.Id).First();
            return Task.CompletedTask;
        });
        return user;
    }

    public ValueTask DisposeAsync() => App.DisposeAsync();

    private static string GetToken(RecordedMail mail) => Uri.UnescapeDataString(TokenPattern().Match(mail.Text!).Groups[1].Value);

    [GeneratedRegex(@"\?token=([^\s)>]+)")]
    private static partial Regex TokenPattern();
}

/// <summary>The real time, moved ahead by as much as a test wants.</summary>
internal sealed class Clock : TimeProvider
{
    public TimeSpan Ahead { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Ahead;
}
