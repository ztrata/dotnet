using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.DependencyInjection;
using Ztrata.Mail;
using Ztrata.Queues;

namespace Ztrata.Authentication.Tests;

public sealed class AccountLinksTests
{
    private const string NewPassword = "a new password";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reset_Links_Work_Once_And_Sign_The_User_Out_Everywhere()
    {
        await using var app = await LinkApp.StartAsync(confirmed: true);
        using var client = await app.SignInAsync();
        var token = await app.GetResetTokenAsync(client);
        var other = await app.GetResetTokenAsync(client);

        // A password that isn't allowed doesn't use up the link.
        await AssertErrorAsync("newPassword", await ResetAsync(client, token, "short"));
        Assert.Equal(LinkApp.Email, await client.WhoAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, token)).StatusCode);
        Assert.Equal("nobody", await client.WhoAsync());
        await AssertErrorAsync("token", await ResetAsync(client, token));
        await AssertErrorAsync("token", await ResetAsync(client, other));

        Assert.Equal(HttpStatusCode.BadRequest, (await client.LoginAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(password: NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Of_The_Same_Reset_Link_At_Once_Only_One_Works()
    {
        await using var app = await LinkApp.StartAsync(confirmed: true);
        using var client = app.App.CreateClient();
        var token = await app.GetResetTokenAsync(client);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => ResetAsync(client, token, $"{NewPassword} {i}")));

        Assert.Single(responses, static response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, responses.Count(static response => response.StatusCode == HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Asking_For_A_Reset_Queues_The_Same_Job_Regardless_Of_Confirmation()
    {
        var queue = new IdleQueue();
        await using var app = await LinkApp.StartAsync(addServices: services => services.AddSingleton<IQueueDriver>(queue), confirmed: true);
        await app.App.AddUserAsync("bob@example.com");
        using var client = app.App.CreateClient();

        foreach (var email in new[] { LinkApp.Email, "bob@example.com", "eve@example.com" })
        {
            var response = await client.PostAsJsonAsync("/forgotpassword", new { email }, Token);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        // The job only has what was typed. The link is made when it runs, so it is never stored.
        Assert.Equal(
            [
                ("ztrata.authentication.send-password-reset", $$"""{"Email":"{{LinkApp.Email}}"}"""),
                ("ztrata.authentication.send-password-reset", """{"Email":"bob@example.com"}"""),
                ("ztrata.authentication.send-password-reset", """{"Email":"eve@example.com"}"""),
            ],
            queue.Jobs.Select(static job => (job.Name, job.Data)));
    }

    [Fact]
    public async Task Unknown_Emails_Get_No_Email()
    {
        await using var app = await LinkApp.StartAsync(confirmed: true);
        using var client = app.App.CreateClient();

        await client.PostAsJsonAsync("/forgotpassword", new { email = "eve@example.com" }, Token);
        await client.PostAsJsonAsync("/forgotpassword", new { email = new string('e', 300) }, Token);
        await client.PostAsJsonAsync("/forgotpassword", new { email = "ADA@example.com" }, Token);

        // Jobs run in order, so the others are done too. It goes to the address that is stored, and not to the one that was typed.
        var mail = await app.WaitForMailAsync();
        Assert.Equal(LinkApp.Email, Assert.Single(mail.To).Email);
        Assert.Single(app.Sent);
    }

    [Fact]
    public async Task Reset_Jobs_Skip_Unconfirmed_Addresses()
    {
        await using var app = await LinkApp.StartAsync();
        await app.App.UseAsync<LinkSender<User>>(sender => sender.SendAsync(new SendPasswordReset(LinkApp.Email), Token));
        Assert.Empty(app.Sent);
    }

    [Fact]
    public async Task Reset_Links_Stop_Working_When_Confirmation_Is_Revoked()
    {
        await using var app = await LinkApp.StartAsync(confirmed: true);
        using var client = app.App.CreateClient();
        var token = await app.GetResetTokenAsync(client);

        await app.App.UseAsync<UserManager<User>>(async users =>
        {
            var user = Assert.IsType<User>(await users.FindByEmailAsync(LinkApp.Email));
            var stamp = user.SecurityStamp;
            user.EmailConfirmed = false;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
            Assert.Equal(stamp, user.SecurityStamp);
        });

        await AssertErrorAsync("token", await ResetAsync(client, token));
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task Links_Start_With_The_Base_Url_And_Not_The_Host_Header()
    {
        await using var app = await LinkApp.StartAsync(static auth => auth.ResetPasswordPath = "/new-password", confirmed: true);
        using var client = app.App.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/forgotpassword") { Content = JsonContent.Create(new { email = LinkApp.Email }) };
        request.Headers.Host = "evil.example";
        (await client.SendAsync(request, Token)).EnsureSuccessStatusCode();

        var mail = await app.WaitForMailAsync();
        Assert.Equal((typeof(ResetPasswordMail), "Reset your password"), (mail.MailableType, mail.Subject));
        Assert.Contains("href=\"https://app.example.com/base/new-password?token=", mail.Html);
        Assert.Contains("1 hour", mail.Text);
        Assert.DoesNotContain("evil.example", mail.Html);
    }

    [Fact]
    public async Task Links_Expire()
    {
        await using var app = await LinkApp.StartAsync(static auth => auth.ConfirmationLinksLastFor = TimeSpan.FromHours(3));
        using var client = await app.SignInAsync();
        var confirm = await app.GetConfirmationTokenAsync(client);
        (await ConfirmAsync(client, confirm)).EnsureSuccessStatusCode();
        var reset = await app.GetResetTokenAsync(client);

        app.Clock.Ahead = TimeSpan.FromMinutes(61);
        await AssertErrorAsync("token", await ResetAsync(client, reset));
        app.Clock.Ahead = TimeSpan.FromMinutes(181);
        await AssertErrorAsync("token", await ConfirmAsync(client, confirm));
        app.Clock.Ahead = TimeSpan.FromMinutes(179);
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(client, confirm)).StatusCode);
    }

    [Fact]
    public async Task Links_Only_Work_For_What_They_Were_Sent_For()
    {
        await using var app = await LinkApp.StartAsync();
        using var client = await app.SignInAsync();
        var confirm = await app.GetConfirmationTokenAsync(client);
        (await ConfirmAsync(client, confirm)).EnsureSuccessStatusCode();
        var reset = await app.GetResetTokenAsync(client);

        await AssertErrorAsync("token", await ResetAsync(client, confirm));
        await AssertErrorAsync("token", await ConfirmAsync(client, reset));
        await AssertErrorAsync("token", await ResetAsync(client, "not a token"));
        await AssertErrorAsync("token", await ResetAsync(client, ""));
        await AssertErrorAsync("token", await ResetAsync(client, reset[..^4] + "AAAA"));
    }

    [Theory]
    [InlineData(LinkApp.Email)]
    [InlineData("nobody@example.com")]
    public async Task Emails_Are_Rate_Limited_Even_For_Unknown_Ones(string email)
    {
        await using var app = await LinkApp.StartAsync(static auth => auth.EmailsPerHour = 2);
        using var client = app.App.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, (await AskAsync(email)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await AskAsync(email.ToUpperInvariant())).StatusCode);
        var response = await AskAsync(email);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(10), response.Headers.RetryAfter?.Delta);

        // Signing in and other emails have limits of their own.
        Assert.Equal(HttpStatusCode.NoContent, (await AskAsync("other@example.com")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);

        Task<HttpResponseMessage> AskAsync(string email) => client.PostAsJsonAsync("/forgotpassword", new { email }, Token);
    }

    [Fact]
    public void Emails_Are_Limited_For_Each_Network()
    {
        using var limiter = new AttemptLimiter(Microsoft.Extensions.Options.Options.Create(new AuthOptions { AttemptsPerMinute = 2 }));
        var address = IPAddress.Parse("10.0.0.1");

        Assert.True(limiter.TryStartEmail(address, "A"));
        Assert.True(limiter.TryStart(address, "B"));
        Assert.False(limiter.TryStartEmail(address, "C"));
        Assert.True(limiter.TryStartEmail(IPAddress.Parse("10.0.0.2"), "C"));
    }

    [Fact]
    public async Task Emails_Are_Confirmed_Even_If_The_Link_Is_Opened_Twice()
    {
        await using var app = await LinkApp.StartAsync();
        using var client = await app.SignInAsync();
        var token = await app.GetConfirmationTokenAsync(client);
        Assert.Equal(typeof(ConfirmEmailMail), app.Sent[0].MailableType);
        Assert.False((await app.GetUserAsync()).EmailConfirmed);

        using var elsewhere = app.App.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(elsewhere, token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(elsewhere, token)).StatusCode);
        Assert.True((await app.GetUserAsync()).EmailConfirmed);

        // Confirming doesn't sign anyone in or out, and there is nothing left to send.
        Assert.Equal("nobody", await elsewhere.WhoAsync());
        Assert.Equal(LinkApp.Email, await client.WhoAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/email", null, Token)).StatusCode);
        await app.GetResetTokenAsync(client);
        Assert.Equal(2, app.Sent.Count);
    }

    [Fact]
    public async Task New_Emails_Replace_The_Old_One_Once_They_Are_Confirmed()
    {
        await using var app = await LinkApp.StartAsync();
        using var here = await app.SignInAsync();
        using var elsewhere = await app.SignInAsync();
        var confirmOld = await app.GetConfirmationTokenAsync(here);
        (await ConfirmAsync(here, confirmOld)).EnsureSuccessStatusCode();
        var reset = await app.GetResetTokenAsync(here);
        var token = await app.GetChangeTokenAsync(here, "Lovelace@example.com");

        Assert.Equal("Lovelace@example.com", Assert.Single(app.Sent[^1].To).Email);
        var notice = Assert.Single(app.Queued);
        Assert.Equal((typeof(EmailChangingMail), LinkApp.Email), (notice.MailableType, Assert.Single(notice.To).Email));
        Assert.Contains("Lovelace@example.com", notice.Text);
        Assert.DoesNotContain("token=", notice.Html);
        Assert.Equal(LinkApp.Email, await here.WhoAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(here, token)).StatusCode);
        var user = await app.GetUserAsync();
        Assert.Equal(("Lovelace@example.com", true), (user.Email, user.EmailConfirmed));
        Assert.Equal("Lovelace@example.com", await here.WhoAsync());
        Assert.Equal("nobody", await elsewhere.WhoAsync());

        // Links to the old address no longer work.
        await AssertErrorAsync("token", await ConfirmAsync(here, confirmOld));
        await AssertErrorAsync("token", await ResetAsync(here, reset));
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(here, token)).StatusCode);
    }

    [Fact]
    public async Task Resetting_The_Password_Cancels_A_New_Email()
    {
        await using var app = await LinkApp.StartAsync(confirmed: true);
        using var client = await app.SignInAsync();
        var stamp = (await app.GetUserAsync()).SecurityStamp;
        var change = await app.GetChangeTokenAsync(client, "eve@example.com");
        (await ResetAsync(client, await app.GetResetTokenAsync(client))).EnsureSuccessStatusCode();

        await AssertErrorAsync("token", await ConfirmAsync(client, change));

        // Also if its job hasn't run by then.
        var sent = app.Sent.Count;
        var user = await app.GetUserAsync();
        await app.App.UseAsync<LinkSender<User>>(sender => sender.SendAsync(new SendEmailConfirmation($"{user.Id}", "eve@example.com", stamp), Token));
        Assert.Equal(sent, app.Sent.Count);
        Assert.Equal(LinkApp.Email, user.Email);
    }

    [Fact]
    public async Task Changing_The_Email_Explains_What_Is_Wrong()
    {
        await using var app = await LinkApp.StartAsync();
        await app.App.AddUserAsync("bob@example.com");
        using var client = await app.SignInAsync();

        await AssertErrorAsync("currentPassword", await ChangeAsync("new@example.com", "wrong"));
        await AssertErrorAsync("email", await ChangeAsync("new@example.com,eve@example.com"));
        await AssertErrorAsync("email", await ChangeAsync("BOB@example.com"));
        Assert.Empty(app.Queued);

        // Someone else can also take the email after the link was sent.
        var token = await app.GetChangeTokenAsync(client, "new@example.com");
        await app.App.AddUserAsync("new@example.com");
        await app.App.UseAsync<IServiceProvider>(async services =>
        {
            var result = await services.GetRequiredService<IAccountLinks<User>>().ConfirmEmailAsync(token);
            Assert.Equal("Email", Assert.Single(result.Errors).Key);

            // The user isn't left with an email that can't be saved.
            await services.GetRequiredService<TestDb>().SaveChangesAsync(Token);
        });
        Assert.Equal(LinkApp.Email, await client.WhoAsync());

        Task<HttpResponseMessage> ChangeAsync(string email, string password = AuthApp.Password) =>
            client.PutAsJsonAsync("/email", new { email, password }, Token);
    }

    [Fact]
    public async Task Email_Change_Password_Checks_Share_An_IP_Limit()
    {
        await using var app = await LinkApp.StartAsync(static auth => auth.AttemptsPerMinute = 2);
        var first = await app.GetUserAsync();
        var second = await app.App.AddUserAsync("bob@example.com");

        await app.App.UseAsync<IServiceProvider>(async services =>
        {
            var accessor = services.GetRequiredService<IHttpContextAccessor>();
            accessor.HttpContext = new DefaultHttpContext();
            accessor.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1");
            try
            {
                var links = services.GetRequiredService<IAccountLinks<User>>();
                var wrong = await links.SendEmailChangeAsync(first, "new@example.com", "wrong");
                Assert.False(wrong.IsRateLimited);
                Assert.Equal("CurrentPassword", Assert.Single(wrong.Errors).Key);
                Assert.True((await links.SendEmailChangeAsync(second, "other@example.com", AuthApp.Password)).Succeeded);

                var limited = await links.SendEmailChangeAsync(first, "new@example.com", "wrong");
                Assert.True(limited.IsRateLimited);
            }
            finally
            {
                accessor.HttpContext = null;
            }
        });
    }

    [Fact]
    public async Task Keeping_The_Current_Email_Sends_Nothing_And_Uses_No_Email_Quota()
    {
        var queue = new IdleQueue();
        await using var app = await LinkApp.StartAsync(
            static auth => auth.EmailsPerHour = 1, services => services.AddSingleton<IQueueDriver>(queue));
        using var client = await app.SignInAsync();

        var response = await client.PutAsJsonAsync("/email", new { email = LinkApp.Email, password = AuthApp.Password }, Token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(queue.Jobs);
        Assert.Empty(app.Queued);

        response = await client.PutAsJsonAsync("/email", new { email = "new@example.com", password = AuthApp.Password }, Token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(queue.Jobs);
        Assert.Single(app.Queued);
    }

    [Theory]
    [InlineData("GET", "text/html", 303, "/confirm-email")]
    [InlineData("DELETE", "text/html", 303, "/confirm-email")]
    [InlineData("GET", "application/json", 403, null)]
    public async Task Routes_Can_Require_A_Confirmed_Email(string method, string accept, int status, string? location)
    {
        await using var app = await LinkApp.StartAsync();
        using var client = app.App.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/reports", Token)).StatusCode);

        await client.LoginAsync();
        var refused = await SendAsync();
        Assert.Equal((status, location), ((int)refused.StatusCode, refused.Headers.Location?.OriginalString));

        // It counts at once, without signing in again.
        (await ConfirmAsync(client, await app.GetConfirmationTokenAsync(client))).EnsureSuccessStatusCode();
        Assert.True((await SendAsync()).IsSuccessStatusCode);

        async Task<HttpResponseMessage> SendAsync()
        {
            using var request = new HttpRequestMessage(new(method), "/reports");
            request.Headers.Add("Accept", accept);
            return await client.SendAsync(request, Token);
        }
    }

    [Fact]
    public async Task Emails_Can_Be_Replaced()
    {
        await using var app = await LinkApp.StartAsync(addServices: static services => services.AddScoped<AccountMails<User>, MyMails>());
        using var client = await app.SignInAsync();

        (await ConfirmAsync(client, await app.GetConfirmationTokenAsync(client))).EnsureSuccessStatusCode();
        await app.GetResetTokenAsync(client);

        Assert.Equal(["Confirm your email", "Hi Ada"], app.Sent.Select(static mail => mail.Subject));
    }

    [Fact]
    public async Task Scoped_Base_Registration_Replaces_Default_Account_Mails()
    {
        await using var app = await AuthApp.StartAsync(static options => options.UseAuthentication<Member, Guid>());
        await app.UseAsync<IServiceProvider>(services =>
        {
            Assert.Same(services.GetRequiredService<MemberMails>(), services.GetRequiredService<AccountMails<Member>>());
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Missing_Settings_Are_Explained_During_The_Request()
    {
        await using var withoutMail = await AuthApp.StartAsync();
        await AssertMessageAsync(withoutMail, "options.UseMail()");
        await using var withoutUrl = await AuthApp.StartAsync(static options => options.UseAuthentication<User>().UseMail());
        await AssertMessageAsync(withoutUrl, "Mail:BaseUrl");

        static Task AssertMessageAsync(AuthApp app, string expected) => app.UseAsync<IAccountLinks<User>>(async links =>
        {
            // Also for an email without a user, as the difference would tell.
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => links.SendPasswordResetAsync("nobody@example.com"));
            Assert.Contains(expected, error.Message);
        });
    }

    [Theory]
    [InlineData(1, "1 minute")]
    [InlineData(60, "1 hour")]
    [InlineData(90, "90 minutes")]
    [InlineData(2880, "2 days")]
    public void Durations_Are_Written_In_Words(int minutes, string expected) =>
        Assert.Equal(expected, new AccountLink(LinkApp.Email, "", TimeSpan.FromMinutes(minutes)).Duration);

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, string token, string password = NewPassword) =>
        client.PostAsJsonAsync("/resetpassword", new { token, password }, Token);

    private static Task<HttpResponseMessage> ConfirmAsync(HttpClient client, string token) =>
        client.PostAsJsonAsync("/confirmemail", new { token }, Token);

    private static async Task AssertErrorAsync(string field, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("errors");
        Assert.Equal(field, Assert.Single(errors.EnumerateObject()).Name);
    }

    private sealed class MyMails : AccountMails<User>
    {
        public override Mailable ResetPassword(User user, AccountLink link) => new MyResetMail(user, link);
    }

    [Scoped(BaseType = typeof(AccountMails<Member>))]
    internal sealed class MemberMails : AccountMails<Member>;

    private sealed class MyResetMail(User user, AccountLink link) : Mailable
    {
        protected override void Build(MailBuilder mail) => mail.To(link.Email).Subject($"Hi {user.Name}").Text($"Go to {link.Url}");
    }

    /// <summary>Stores jobs, and never runs them.</summary>
    private sealed class IdleQueue : IQueueDriver
    {
        public ConcurrentQueue<JobMessage> Jobs { get; } = [];

        public Task EnqueueAsync(JobMessage job, TimeSpan delay, CancellationToken cancellationToken)
        {
            Jobs.Enqueue(job);
            return Task.CompletedTask;
        }

        public async Task<JobClaim> ClaimAsync(TimeSpan reservation, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new OperationCanceledException(cancellationToken);
        }

        public Task<bool> ExtendAsync(JobClaim claim, TimeSpan reservation, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> CompleteAsync(JobClaim claim, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> FailAsync(JobClaim claim, Exception exception, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> RetryAsync(JobClaim claim, TimeSpan delay, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> ReleaseAsync(JobClaim claim, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> IsPendingAsync(string id, CancellationToken cancellationToken) => Task.FromResult(true);
    }
}
