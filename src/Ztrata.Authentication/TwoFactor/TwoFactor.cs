using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Ztrata.Authentication;

/// <summary>Authenticator enrollment for a user. Map this entity to enable two-factor password sign-in.</summary>
public sealed class TwoFactor<TUser, TKey>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
    public TKey UserId { get; set; } = default!;

    [JsonIgnore, ForeignKey(nameof(UserId))]
    public TUser User { get; set; } = null!;

    public bool Enabled { get; set; }

    [JsonIgnore]
    public string ProtectedKey { get; set; } = "";

    [JsonIgnore]
    public string? ProtectedRecoveryCodes { get; set; }

    [JsonIgnore, ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
}
