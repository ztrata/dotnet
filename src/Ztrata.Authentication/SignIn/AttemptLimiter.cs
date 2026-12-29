using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ztrata.Authentication;

/// <summary>Limits how often passwords can be tried, whether that is one account from many places or many accounts from one.</summary>
internal sealed class AttemptLimiter(IOptions<AuthOptions> options) : IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(key =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new()
        {
            PermitLimit = options.Value.AttemptsPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0,
        }));

    /// <param name="address">Null if it isn't known, such as in tests.</param>
    /// <param name="email">The normalized email. It counts whether or not there is such a user, as the answer would otherwise tell.</param>
    public bool TryStart(IPAddress? address, string? email)
    {
        // Longer emails can't have a user, so they aren't worth the memory.
        var account = email is { Length: <= 256 } ? $"email {email}" : "email";
        return (address is null || TryStart($"address {GetNetwork(address)}")) && TryStart(account);
    }

    public void Dispose() => _limiter.Dispose();

    private bool TryStart(string key)
    {
        using var lease = _limiter.AttemptAcquire(key);
        return lease.IsAcquired;
    }

    /// <summary>With IPv6, one person usually has all of the addresses that start with the same 64 bits.</summary>
    private static string GetNetwork(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8))
            : address.ToString();
    }
}
