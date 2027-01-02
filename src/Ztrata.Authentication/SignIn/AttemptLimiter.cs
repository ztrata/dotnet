using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ztrata.Authentication;

/// <summary>
/// Limits how often passwords can be tried and emails asked for, whether that is one account from many places or many accounts from one.
/// </summary>
internal sealed class AttemptLimiter(IOptions<AuthOptions> options) : IDisposable
{
    private readonly PartitionedRateLimiter<string> _attempts = Create(() => options.Value.AttemptsPerMinute, TimeSpan.FromMinutes(1));
    private readonly PartitionedRateLimiter<string> _emails = Create(() => options.Value.EmailsPerHour, TimeSpan.FromHours(1));

    /// <param name="address">Null if it isn't known, such as in tests.</param>
    /// <param name="email">The normalized email. It counts whether or not there is such a user, as the answer would otherwise tell.</param>
    public bool TryStart(IPAddress? address, string? email) => TryStart(address) && TryStart(_attempts, GetKey(email));

    /// <summary>For attempts without an email, such as with a passkey.</summary>
    /// <inheritdoc cref="TryStart(IPAddress?, string?)" path="/param"/>
    public bool TryStart(IPAddress? address) => address is null || TryStart(_attempts, $"address {GetNetwork(address)}");

    /// <summary>The same for sending an email. Each address has a limit of its own, so that nobody's inbox can be flooded.</summary>
    /// <inheritdoc cref="TryStart(IPAddress?, string?)" path="/param"/>
    public bool TryStartEmail(IPAddress? address, string? email) => TryStart(address) && TryStart(_emails, GetKey(email));

    public void Dispose()
    {
        _attempts.Dispose();
        _emails.Dispose();
    }

    private static PartitionedRateLimiter<string> Create(Func<int> getLimit, TimeSpan window) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetSlidingWindowLimiter(key, _ => new()
        {
            PermitLimit = getLimit(),
            Window = window,
            SegmentsPerWindow = 6,
            QueueLimit = 0,
        }));

    // Longer emails can't have a user, so they aren't worth the memory.
    private static string GetKey(string? email) => email is { Length: <= 256 } ? $"email {email}" : "email";

    private static bool TryStart(PartitionedRateLimiter<string> limiter, string key)
    {
        using var lease = limiter.AttemptAcquire(key);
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
