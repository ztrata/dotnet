using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Identity;

namespace Ztrata.Authentication;

/// <summary>
/// Takes as long as checking a real password, for emails without a user. A faster answer would tell that there is none.
/// </summary>
internal sealed class DecoyPassword<TUser>
    where TUser : class
{
    // Only there for hashers that expect a user. Its constructor may need values that aren't known here.
    private readonly TUser _user = (TUser)RuntimeHelpers.GetUninitializedObject(typeof(TUser));
    private volatile string? _hash;

    /// <summary>Makes the hash that is checked. Call it for every attempt, so that the first one doesn't stand out either.</summary>
    public void Prepare(IPasswordHasher<TUser> hasher) => _hash ??= hasher.HashPassword(_user, Guid.NewGuid().ToString());

    public void Check(IPasswordHasher<TUser> hasher, string password) => hasher.VerifyHashedPassword(_user, _hash!, password);
}
