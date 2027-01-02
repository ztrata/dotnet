using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Validation;

namespace Ztrata.Authentication;

/// <summary>
/// Whether something worked, and what was wrong if it didn't. Return it from a route to respond with the errors,
/// in the same way as when a request isn't valid.
/// </summary>
public sealed class AuthResult : IResult
{
    private AuthResult(IReadOnlyDictionary<string, string[]> errors) => Errors = errors;

    public bool Succeeded => Errors.Count == 0;

    /// <summary>The password was accepted, and the pending sign-in now needs an authenticator or recovery code.</summary>
    public bool RequiresTwoFactor { get; private init; }

    /// <summary>Whether there were too many attempts, so that this one wasn't even tried.</summary>
    public bool IsRateLimited { get; private init; }

    private TimeSpan RetryAfter { get; init; }

    /// <summary>The messages for each field, such as <c>Email</c>. Those about nothing in particular have an empty name.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    internal static AuthResult Success { get; } = new(new Dictionary<string, string[]>());

    internal static AuthResult TwoFactorRequired { get; } =
        new(CreateErrors("Code", "Enter your two-factor authentication code to continue.")) { RequiresTwoFactor = true };

    /// <summary>Says the same for a wrong email, a wrong password and a locked account, as the difference would tell who has an account.</summary>
    internal static AuthResult WrongCredentials { get; } = Fail("Email", "The email or password is wrong, or there were too many attempts.");

    /// <summary>For a user who is signed in already.</summary>
    internal static AuthResult WrongPassword { get; } = Fail("Password", "The password is wrong, or there were too many attempts.");

    /// <summary>Doesn't say why, which is in the log. An account that is locked looks the same as a passkey that was removed.</summary>
    internal static AuthResult WrongPasskey { get; } = Fail("Passkey", "This passkey didn't work. Try again, or use another way to sign in.");

    internal static AuthResult PasskeyNotAdded { get; } = Fail("Passkey", "The passkey could not be added. Try again.");

    internal static AuthResult RateLimited(string field) => new(CreateErrors(field, "There were too many attempts. Try again in a minute."))
    {
        IsRateLimited = true,
        RetryAfter = TimeSpan.FromMinutes(1),
    };

    internal static AuthResult TooManyEmails { get; } = new(CreateErrors("Email", "Too many emails were asked for. Try again later."))
    {
        IsRateLimited = true,
        RetryAfter = TimeSpan.FromMinutes(10),
    };

    /// <summary>Doesn't say why, as the link may be someone else's.</summary>
    internal static AuthResult InvalidLink { get; } = Fail("Token", "This link no longer works. Ask for a new one.");

    internal static AuthResult Fail(string field, string message) => new(CreateErrors(field, message));

    /// <param name="passwordField">The field with the new password.</param>
    internal static AuthResult From(IdentityResult result, string passwordField) => result.Succeeded
        ? Success
        : new(result.Errors
            .GroupBy(error => GetField(error.Code, passwordField), static error => error.Description)
            .ToDictionary(static errors => errors.Key, static errors => errors.ToArray()));

    public async Task ExecuteAsync(HttpContext context)
    {
        if (Succeeded)
        {
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        var naming = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions.PropertyNamingPolicy;
        var errors = Errors.ToDictionary(error => naming?.ConvertName(error.Key) ?? error.Key, static error => error.Value);
        if (context.Features.Get<IValidationResponder>() is { } responder && await responder.TryRespondAsync(context, errors))
        {
            return;
        }

        if (IsRateLimited)
        {
            context.Response.Headers.RetryAfter = ((int)RetryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        await Results.ValidationProblem(
            errors,
            statusCode: IsRateLimited ? StatusCodes.Status429TooManyRequests : StatusCodes.Status400BadRequest).ExecuteAsync(context);
    }

    private static Dictionary<string, string[]> CreateErrors(string field, string message) => new() { [field] = [message] };

    private static string GetField(string code, string passwordField) => code switch
    {
        nameof(IdentityErrorDescriber.PasswordMismatch) => "CurrentPassword",
        _ when code.StartsWith("Password", StringComparison.Ordinal) => passwordField,
        _ when code.EndsWith("Email", StringComparison.Ordinal) => "Email",
        _ => "",
    };
}
