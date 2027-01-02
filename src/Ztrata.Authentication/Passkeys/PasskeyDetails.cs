namespace Ztrata.Authentication;

/// <summary>What a user can see of one of their passkeys.</summary>
/// <param name="LastUsedAt">Null if the user hasn't used it since they added it.</param>
public sealed record PasskeyDetails(int Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt);
