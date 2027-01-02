using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ztrata;
using Ztrata.Authentication;

// The same namespace as AddZtrata(), so that Program.cs doesn't need a using.
namespace Microsoft.AspNetCore.Builder;

public static class AuthExtensions
{
    /// <summary>Lets users sign in with <see cref="IAuthenticator{TUser}"/>, and routes get them with <c>[CurrentUser]</c>.</summary>
    /// <typeparam name="TUser">The model of a user. It must be in a <c>DbContext</c> that is registered with <c>UseData</c>.</typeparam>
    public static ZOptions UseAuthentication<TUser>(this ZOptions options, Action<AuthOptions>? configure = null)
        where TUser : Authenticatable<TUser> =>
        options.UseAuthentication<TUser, int>(configure);

    /// <inheritdoc cref="UseAuthentication{TUser}"/>
    /// <typeparam name="TKey">The type of the user's key.</typeparam>
    public static ZOptions UseAuthentication<TUser, TKey>(this ZOptions options, Action<AuthOptions>? configure = null)
        where TUser : Authenticatable<TUser, TKey>
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(options);

        var services = options.Services;
        if (services.All(static service => service.ServiceType != typeof(IAuthenticator<TUser>)))
        {
            AddServices<TUser, TKey>(services);
        }

        if (configure is not null)
        {
            services.Configure(configure);
        }

        return options;
    }

    private static void AddServices<TUser, TKey>(IServiceCollection services)
        where TUser : Authenticatable<TUser, TKey>
        where TKey : notnull
    {
        services.AddOptions<AuthOptions>()
            .Validate(static auth => auth.LoginPath.HasValue, "The LoginPath can't be empty.")
            .Validate(static auth => auth.RememberFor > TimeSpan.Zero, "RememberFor must be more than zero.")
            .Validate(static auth => auth.AttemptsPerMinute > 0, "AttemptsPerMinute must be more than zero.")
            .Validate(static auth => auth.ResetPasswordPath.HasValue, "The ResetPasswordPath can't be empty.")
            .Validate(static auth => auth.ConfirmEmailPath.HasValue, "The ConfirmEmailPath can't be empty.")
            .Validate(static auth => auth.ConfirmLoginPath.HasValue, "The ConfirmLoginPath can't be empty.")
            .Validate(static auth => auth.RecentLoginsLastFor > TimeSpan.Zero, "RecentLoginsLastFor must be more than zero.")
            .Validate(static auth => auth.ResetLinksLastFor > TimeSpan.Zero, "ResetLinksLastFor must be more than zero.")
            .Validate(static auth => auth.ConfirmationLinksLastFor > TimeSpan.Zero, "ConfirmationLinksLastFor must be more than zero.")
            .Validate(static auth => auth.EmailsPerHour > 0, "EmailsPerHour must be more than zero.")
            .ValidateOnStart();

        // Before Identity's services, which leave out the ones that are already there.
        services.AddScoped<IUserValidator<TUser>, EmailValidator<TUser>>();
        services.AddScoped<UserStore<TUser, TKey>>();
        services.AddScoped<IUserStore<TUser>>(static provider => provider.GetRequiredService<UserStore<TUser, TKey>>());
        services.AddScoped<IUniqueEmails<TUser>>(static provider => provider.GetRequiredService<UserStore<TUser, TKey>>());
        services.AddIdentityCore<TUser>(static identity =>
        {
            // Long passwords are safer than short ones with symbols, which people tend to pick in the same few ways.
            identity.Password.RequiredLength = 8;
            identity.Password.RequiredUniqueChars = 1;
            identity.Password.RequireDigit = false;
            identity.Password.RequireLowercase = false;
            identity.Password.RequireUppercase = false;
            identity.Password.RequireNonAlphanumeric = false;
        }).AddDefaultTokenProviders();

        services.AddAuthorization();
        services.AddAuthentication(AuthCookie.Scheme)
            .AddCookie(AuthCookie.Scheme)
            .AddCookie(TwoFactors<TUser, TKey>.Scheme);
        services.AddOptions<CookieAuthenticationOptions>(AuthCookie.Scheme)
            .Configure<IOptions<AuthOptions>, IHostEnvironment>(static (cookie, auth, environment) =>
                AuthCookie.Configure<TUser>(cookie, auth.Value, environment));
        services.AddOptions<CookieAuthenticationOptions>(TwoFactors<TUser, TKey>.Scheme)
            .Configure<IHostEnvironment, TimeProvider>(static (cookie, environment, clock) =>
            {
                cookie.TimeProvider = clock;
                cookie.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                cookie.SlidingExpiration = false;
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SameSite = SameSiteMode.Strict;
                cookie.Cookie.SecurePolicy = environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            });

        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AttemptLimiter>();
        services.AddSingleton<DecoyPassword<TUser>>();
        services.AddScoped<IAuthenticator<TUser>, Authenticator<TUser, TKey>>();
        services.AddScoped<TwoFactors<TUser, TKey>>();
        services.AddScoped<ITwoFactors<TUser>>(static provider => provider.GetRequiredService<TwoFactors<TUser, TKey>>());
        services.AddScoped<IAuthorizationHandler, ConfirmedEmailHandler<TUser>>();
        services.AddSingleton<IAuthorizationHandler, RecentLoginHandler>();

        // Users sign in without entering an email first, which only works with passkeys that the device can list.
        services.Configure<IdentityPasskeyOptions>(static passkeys => passkeys.ResidentKeyRequirement = "required");
        services.TryAddScoped<IPasskeyHandler<TUser>, PasskeyHandler<TUser>>();
        services.AddSingleton<PasskeyChallenges>();
        services.AddScoped<IPasskeys<TUser>, Passkeys<TUser, TKey>>();

        services.AddSingleton<LinkTokens>();
        services.TryAddScoped<AccountMails<TUser>>();
        services.AddScoped<LinkSender<TUser>>();
        services.AddScoped<IAccountLinks<TUser>, AccountLinks<TUser>>();
        LinkJobs.Register<TUser>(services);
    }
}
