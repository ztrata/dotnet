using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Ztrata.Data;

namespace Ztrata.Authentication;

/// <summary>
/// A passkey that a user can sign in with. Add a <c>DbSet&lt;Passkey&lt;User, int&gt;&gt;</c> to the context with the users to turn
/// passkeys on, and use <see cref="IPasskeys{TUser}"/> to change them.
/// </summary>
/// <typeparam name="TUser">The model of a user.</typeparam>
/// <typeparam name="TKey">The type of the user's key.</typeparam>
[Index("CredentialId", IsUnique = true)]
public sealed class Passkey<TUser, TKey> : Model<Passkey<TUser, TKey>>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    /// <summary>The longest name a passkey can have.</summary>
    internal const int MaxNameLength = 100;

    [JsonIgnore]
    public TKey UserId { get; internal set; } = default!;

    [JsonIgnore, ForeignKey(nameof(UserId))]
    public TUser? User { get; internal set; }

    /// <summary>What the user calls it, to tell it from their others.</summary>
    [MaxLength(MaxNameLength)]
    public string Name { get; internal set; } = "";

    /// <summary>When the user last signed in with it, or confirmed that it's them. Null if they haven't yet.</summary>
    public DateTimeOffset? LastUsedAt { get; internal set; }

    /// <summary>What the user's device knows the passkey by. The standard allows up to 1023 bytes.</summary>
    [JsonIgnore, MaxLength(1023)]
    public byte[] CredentialId { get; internal set; } = [];

    /// <summary>Checks the signatures of the passkey. The private key never leaves the user's device.</summary>
    [JsonIgnore]
    public byte[] PublicKey { get; internal set; } = [];

    /// <summary>Goes up with each use on some devices, so that a copy of the passkey stands out.</summary>
    [JsonIgnore]
    public long SignCount { get; internal set; }

    /// <summary>How browsers can reach the device, such as <c>usb,nfc</c>.</summary>
    [JsonIgnore, MaxLength(100)]
    public string Transports { get; internal set; } = "";

    [JsonIgnore]
    public bool IsUserVerified { get; internal set; }

    [JsonIgnore]
    public bool IsBackupEligible { get; internal set; }

    [JsonIgnore]
    public bool IsBackedUp { get; internal set; }
}
