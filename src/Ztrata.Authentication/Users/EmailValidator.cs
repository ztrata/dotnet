using System.Buffers;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Ztrata.Authentication;

/// <summary>Finds out whether another user has the same email, without knowing the type of the key.</summary>
internal interface IUniqueEmails<TUser>
{
    Task<bool> IsTakenAsync(TUser user, CancellationToken cancellationToken);
}

/// <summary>Replaces Identity's own validator, which has rules for usernames that some emails don't follow.</summary>
internal sealed class EmailValidator<TUser>(IUniqueEmails<TUser> emails, IdentityErrorDescriber errors) : IUserValidator<TUser>
    where TUser : class
{
    // These have a meaning in lists of addresses, so an email to the user could otherwise go to someone else.
    private static readonly SearchValues<char> Separators = SearchValues.Create("<>(),;");
    private static readonly EmailAddressAttribute Format = new();

    public async Task<IdentityResult> ValidateAsync(UserManager<TUser> manager, TUser user)
    {
        var email = await manager.GetEmailAsync(user);
        if (string.IsNullOrEmpty(email)
            || email.Length > 256
            || email.AsSpan().ContainsAny(Separators)
            || email.Any(static c => char.IsControl(c) || char.IsWhiteSpace(c))
            || !Format.IsValid(email))
        {
            return IdentityResult.Failed(errors.InvalidEmail(email));
        }

        return await emails.IsTakenAsync(user, CancellationToken.None)
            ? IdentityResult.Failed(errors.DuplicateEmail(email))
            : IdentityResult.Success;
    }
}
