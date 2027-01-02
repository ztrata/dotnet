using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Authentication.Tests;

/// <summary>An app where users can sign in, with a database of its own.</summary>
internal sealed class AuthApp : IAsyncDisposable
{
    public const string Password = "correct horse";

    private readonly string _file = Path.Combine(Path.GetTempPath(), $"ztrata-auth-{Guid.NewGuid():N}.db");
    private readonly WebApplication _app;

    private AuthApp(Action<ZOptions> use, Action<IServiceCollection>? addServices, string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.Configure<PasswordHasherOptions>(static hasher => hasher.IterationCount = 1000);
        addServices?.Invoke(builder.Services);
        builder.AddZtrata(options =>
        {
            options.UseData<TestDb>(db => db.UseSqlite($"Data Source={_file};Pooling=False"));
            use(options);
        });
        _app = builder.Build();
        _app.UseZtrata();
    }

    public IServiceProvider Services => _app.Services;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static async Task<AuthApp> StartAsync(
        Action<ZOptions>? use = null, Action<IServiceCollection>? addServices = null, string environment = "Development")
    {
        var app = new AuthApp(use ?? (static options => options.UseAuthentication<User>()), addServices, environment);
        await app.UseAsync<TestDb>(static db => db.Database.EnsureCreatedAsync(Token));
        await app._app.StartAsync(Token);
        return app;
    }

    /// <summary>Creates a client that keeps cookies, as a browser does.</summary>
    public HttpClient CreateClient() => new(new CookieContainerHandler { InnerHandler = _app.GetTestServer().CreateHandler() })
    {
        BaseAddress = new("http://localhost"),
    };

    public async Task<User> AddUserAsync(string email = "ada@example.com", bool confirmed = false)
    {
        var user = new User { Name = "Ada", Email = email, EmailConfirmed = confirmed };
        await UseAsync<IAuthenticator<User>>(async auth => Assert.True((await auth.RegisterAsync(user, Password)).Succeeded));
        return user;
    }

    /// <summary>Uses a service in a scope of its own, as each request does.</summary>
    public async Task UseAsync<T>(Func<T, Task> use)
        where T : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        await use(scope.ServiceProvider.GetRequiredService<T>());
    }

    public async ValueTask DisposeAsync()
    {
        // Lets jobs finish, as they use the database too.
        await _app.StopAsync(CancellationToken.None);
        await _app.DisposeAsync();
        File.Delete(_file);
    }
}

internal static class ClientExtensions
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> LoginAsync(
        this HttpClient client, string email = "ada@example.com", string password = AuthApp.Password, bool remember = false) =>
        client.PostAsJsonAsync("/login", new { email, password, remember }, Token);

    /// <summary>The email of who is signed in, according to a route.</summary>
    public static Task<string> WhoAsync(this HttpClient client) => client.GetStringAsync("/me", Token);
}

/// <summary>Counts how often passwords are checked, which is what takes the time.</summary>
internal sealed class CountingHasher : IPasswordHasher<User>
{
    private readonly PasswordHasher<User> _hasher = new();

    public ConcurrentQueue<string> Checked { get; } = [];

    public string HashPassword(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
    {
        Checked.Enqueue(providedPassword);
        return _hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
    }
}
