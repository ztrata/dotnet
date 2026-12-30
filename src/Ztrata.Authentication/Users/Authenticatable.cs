using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Ztrata.Data;

namespace Ztrata.Authentication;

/// <summary>A user who can sign in, with an <see cref="int"/> key.</summary>
/// <typeparam name="TSelf">The model itself, as in <c>class User : Authenticatable&lt;User&gt;</c>.</typeparam>
public abstract class Authenticatable<TSelf> : Authenticatable<TSelf, int>
    where TSelf : Authenticatable<TSelf>;

/// <summary>
/// A user who can sign in, with a key of your choice. What is private, such as the password's hash, is left out of JSON,
/// and is ignored when JSON is read.
/// </summary>
/// <typeparam name="TSelf">The model itself, as in <c>class User : Authenticatable&lt;User, Guid&gt;</c>.</typeparam>
/// <typeparam name="TKey">The type of the key.</typeparam>
[Index("NormalizedEmail", IsUnique = true)]
public abstract class Authenticatable<TSelf, TKey> : Model<TSelf, TKey>
    where TSelf : Authenticatable<TSelf, TKey>
    where TKey : notnull
{
    /// <summary>What the user signs in with. No two users can have the same one, even if the case differs.</summary>
    [MaxLength(256)]
    public required string Email
    {
        get;
        set
        {
            field = value;

            // Set here, so that it is also right for users that are saved without UserManager.
            NormalizedEmail = value?.Normalize().ToUpperInvariant() ?? "";
        }
    }

    /// <summary>The email in upper case, to find the user by and to keep emails unique.</summary>
    [JsonIgnore, MaxLength(256)]
    public string NormalizedEmail { get; protected set; } = "";

    /// <summary>Whether the user has shown that the email is theirs.</summary>
    public bool EmailConfirmed { get; set; }

    /// <summary>Set it with <see cref="IAuthenticator{TUser}"/> or <c>UserManager</c>, which hash the password. Null if the user has none.</summary>
    [JsonIgnore]
    public string? PasswordHash { get; set; }

    /// <summary>Changes with the password, which signs the user out everywhere.</summary>
    [JsonIgnore, MaxLength(64)]
    public string SecurityStamp { get; set; } = NewStamp();

    /// <summary>Changes whenever <c>UserManager</c> saves the user, so that two changes at once can't undo each other.</summary>
    [JsonIgnore, MaxLength(64), ConcurrencyCheck]
    public string ConcurrencyStamp { get; set; } = NewStamp();

    /// <summary>How many wrong passwords there were since the last right one, or since the account was locked.</summary>
    [JsonIgnore]
    public int AccessFailedCount { get; set; }

    /// <summary>When the account is no longer locked, if it has been.</summary>
    [JsonIgnore]
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <summary>Whether too many wrong passwords lock the account.</summary>
    [JsonIgnore]
    public bool LockoutEnabled { get; set; } = true;

    internal static string NewStamp() => Guid.NewGuid().ToString("N");
}
