using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ztrata.Data;

namespace Ztrata.Authentication;

/// <summary>Lets Identity's <see cref="UserManager{TUser}"/> store users as models. The email is also the username.</summary>
internal sealed class UserStore<TUser, TKey>(IServiceProvider services, IdentityErrorDescriber errors) :
    IQueryableUserStore<TUser>,
    IUserPasswordStore<TUser>,
    IUserEmailStore<TUser>,
    IUserSecurityStampStore<TUser>,
    IUserLockoutStore<TUser>,
    IUserAuthenticatorKeyStore<TUser>,
    IUserPasskeyStore<TUser>,
    IUniqueEmails<TUser>
    where TUser : Authenticatable<TUser, TKey>
    where TKey : notnull
{
    private readonly DbContext _db = ModelSources.GetContext(services, typeof(TUser));

    private IDataProtector AuthenticatorKeys => services.GetRequiredService<IDataProtectionProvider>()
        .CreateProtector("Ztrata.Authentication.AuthenticatorKeys", typeof(TUser).FullName!);

    internal async Task<TwoFactor<TUser, TKey>?> FindTwoFactorAsync(TUser user, CancellationToken cancellationToken = default) =>
        _db.Model.FindEntityType(typeof(TwoFactor<TUser, TKey>)) is null
            ? null
            : await _db.Set<TwoFactor<TUser, TKey>>().FindAsync([user.Id], cancellationToken);

    public async Task<string?> GetAuthenticatorKeyAsync(TUser user, CancellationToken cancellationToken) =>
        await FindTwoFactorAsync(user, cancellationToken) is { } factor
            ? AuthenticatorKeys.Unprotect(factor.ProtectedKey)
            : null;

    public async Task SetAuthenticatorKeyAsync(TUser user, string key, CancellationToken cancellationToken)
    {
        var factor = await FindTwoFactorAsync(user, cancellationToken);
        if (factor is null)
        {
            factor = new() { UserId = user.Id };
            _db.Add(factor);
        }

        factor.ProtectedKey = AuthenticatorKeys.Protect(key);
        factor.ProtectedRecoveryCodes = null;
        factor.Enabled = false;
        factor.Version = Guid.NewGuid();
    }

    internal void RemoveTwoFactor(TwoFactor<TUser, TKey> factor) => _db.Remove(factor);

    // Browsers may add others, which would only be passed back to them.
    private static readonly string[] KnownTransports = ["ble", "hybrid", "internal", "nfc", "smart-card", "usb"];

    public IQueryable<TUser> Users => _db.Set<TUser>();

    private DbSet<Passkey<TUser, TKey>> Passkeys => _db.Model.FindEntityType(typeof(Passkey<TUser, TKey>)) is not null
        ? _db.Set<Passkey<TUser, TKey>>()
        : throw new InvalidOperationException(
            $"'{_db.GetType().Name}' has nowhere to store passkeys. Add a DbSet<Passkey<{typeof(TUser).Name}, {typeof(TKey).Name}>> to it, and create a migration.");

    public async Task<IdentityResult> CreateAsync(TUser user, CancellationToken cancellationToken)
    {
        try
        {
            await user.SaveAsync(_db, cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateException)
        {
            // Otherwise, whatever is saved next in this context would try to add the user again.
            _db.Entry(user).State = EntityState.Detached;
            if (await IsTakenAsync(user, user.NormalizedEmail, cancellationToken))
            {
                return IdentityResult.Failed(errors.DuplicateEmail(user.Email));
            }

            throw;
        }
    }

    public async Task<IdentityResult> UpdateAsync(TUser user, CancellationToken cancellationToken)
    {
        var entry = _db.Entry(user);
        if (entry.State == EntityState.Detached)
        {
            // Attached first, so that the stamp the user was loaded with is the one that is checked.
            _db.Attach(user);
            entry.State = EntityState.Modified;
        }

        user.ConcurrencyStamp = Authenticatable<TUser, TKey>.NewStamp();
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return IdentityResult.Failed(errors.ConcurrencyFailure());
        }
        catch (DbUpdateException) when (entry.Property(static user => user.NormalizedEmail).IsModified)
        {
            if (await IsTakenAsync(user, user.NormalizedEmail, cancellationToken))
            {
                return IdentityResult.Failed(errors.DuplicateEmail(user.Email));
            }

            throw;
        }
    }

    public async Task<IdentityResult> DeleteAsync(TUser user, CancellationToken cancellationToken)
    {
        try
        {
            await user.DeleteAsync(_db, cancellationToken);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return IdentityResult.Failed(errors.ConcurrencyFailure());
        }
    }

    public async Task<TUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
        UserKey<TKey>.TryRead(userId, out var key) ? await Model<TUser, TKey>.FindAsync(_db, key!, cancellationToken) : null;

    public async Task<TUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        await Users.SingleOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<TUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        FindByEmailAsync(normalizedUserName, cancellationToken);

    /// <summary>Also looks at users that queries leave out, such as soft-deleted ones, as the database does so too.</summary>
    public async Task<bool> IsTakenAsync(TUser user, string? normalizedEmail, CancellationToken cancellationToken)
    {
        var id = user.Id;
        return await Users.IgnoreQueryFilters().AsNoTracking().AnyAsync(
            other => other.NormalizedEmail == normalizedEmail && !other.Id.Equals(id), cancellationToken);
    }

    public Task<string> GetUserIdAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(UserKey<TKey>.Write(user.Id));

    public Task<string?> GetUserNameAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.Email);

    public Task SetUserNameAsync(TUser user, string? userName, CancellationToken cancellationToken)
    {
        if (user.Email != userName)
        {
            (user.Email, user.EmailConfirmed) = (userName!, false);
        }

        return Task.CompletedTask;
    }

    public Task<string?> GetEmailAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.Email);

    public Task SetEmailAsync(TUser user, string? email, CancellationToken cancellationToken)
    {
        user.Email = email!;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(TUser user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.NormalizedEmail);

    public Task<string?> GetNormalizedEmailAsync(TUser user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.NormalizedEmail);

    // The model does this itself whenever its email changes.
    public Task SetNormalizedUserNameAsync(TUser user, string? normalizedName, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task SetNormalizedEmailAsync(TUser user, string? normalizedEmail, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> GetEmailConfirmedAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.EmailConfirmed);

    public Task SetEmailConfirmedAsync(TUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.PasswordHash);

    public Task SetPasswordHashAsync(TUser user, string? passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<bool> HasPasswordAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.PasswordHash is not null);

    public Task<string?> GetSecurityStampAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.SecurityStamp);

    public Task SetSecurityStampAsync(TUser user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<int> GetAccessFailedCountAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.AccessFailedCount);

    public Task<int> IncrementAccessFailedCountAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(++user.AccessFailedCount);

    public Task ResetAccessFailedCountAsync(TUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount = 0;
        return Task.CompletedTask;
    }

    public Task<bool> GetLockoutEnabledAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.LockoutEnabled);

    public Task SetLockoutEnabledAsync(TUser user, bool enabled, CancellationToken cancellationToken)
    {
        user.LockoutEnabled = enabled;
        return Task.CompletedTask;
    }

    public Task<DateTimeOffset?> GetLockoutEndDateAsync(TUser user, CancellationToken cancellationToken) => Task.FromResult(user.LockoutEnd);

    public Task SetLockoutEndDateAsync(TUser user, DateTimeOffset? lockoutEnd, CancellationToken cancellationToken)
    {
        user.LockoutEnd = lockoutEnd;
        return Task.CompletedTask;
    }

    // Like the setters above, these leave saving to UserManager, which updates the user right after.
    public async Task AddOrUpdatePasskeyAsync(TUser user, UserPasskeyInfo passkey, CancellationToken cancellationToken)
    {
        if (await FindAsync(user, passkey.CredentialId, cancellationToken) is not { } model)
        {
            model = new()
            {
                UserId = user.Id,
                CredentialId = passkey.CredentialId,
                PublicKey = passkey.PublicKey,
                Transports = string.Join(',', KnownTransports.Intersect(passkey.Transports ?? [])),
                IsBackupEligible = passkey.IsBackupEligible,
            };
            Passkeys.Add(model);
        }

        model.Name = passkey.Name ?? "";
        model.SignCount = passkey.SignCount;
        model.IsUserVerified = passkey.IsUserVerified;
        model.IsBackedUp = passkey.IsBackedUp;
    }

    public async Task<IList<UserPasskeyInfo>> GetPasskeysAsync(TUser user, CancellationToken cancellationToken) =>
        [.. (await ListPasskeysAsync(user, cancellationToken)).Select(ToInfo)];

    public async Task<TUser?> FindByPasskeyIdAsync(byte[] credentialId, CancellationToken cancellationToken)
    {
        var owner = await Passkeys.AsNoTracking()
            .Where(passkey => passkey.CredentialId == credentialId)
            .Select(static passkey => new { passkey.UserId })
            .SingleOrDefaultAsync(cancellationToken);
        return owner is null ? null : await Model<TUser, TKey>.FindAsync(_db, owner.UserId, cancellationToken);
    }

    public async Task<UserPasskeyInfo?> FindPasskeyAsync(TUser user, byte[] credentialId, CancellationToken cancellationToken) =>
        await FindAsync(user, credentialId, cancellationToken) is { } passkey ? ToInfo(passkey) : null;

    public async Task RemovePasskeyAsync(TUser user, byte[] credentialId, CancellationToken cancellationToken)
    {
        if (await FindAsync(user, credentialId, cancellationToken) is { } passkey)
        {
            Passkeys.Remove(passkey);
        }
    }

    public async Task SetPasskeyUsedAsync(TUser user, byte[] credentialId, DateTimeOffset time, CancellationToken cancellationToken)
    {
        if (await FindAsync(user, credentialId, cancellationToken) is { } passkey)
        {
            passkey.LastUsedAt = time;
        }
    }

    public Task<List<Passkey<TUser, TKey>>> ListPasskeysAsync(TUser user, CancellationToken cancellationToken)
    {
        var id = user.Id;
        return Passkeys.Where(passkey => passkey.UserId.Equals(id)).OrderBy(static passkey => passkey.Id).ToListAsync(cancellationToken);
    }

    private Task<Passkey<TUser, TKey>?> FindAsync(TUser user, byte[] credentialId, CancellationToken cancellationToken)
    {
        var id = user.Id;
        return Passkeys.SingleOrDefaultAsync(
            passkey => passkey.CredentialId == credentialId && passkey.UserId.Equals(id), cancellationToken);
    }

    /// <summary>What the device said when the passkey was made isn't stored, as nothing uses it after that.</summary>
    private static UserPasskeyInfo ToInfo(Passkey<TUser, TKey> passkey) => new(
        passkey.CredentialId,
        passkey.PublicKey,
        new(passkey.CreatedAt, TimeSpan.Zero),
        (uint)passkey.SignCount,
        passkey.Transports.Split(',', StringSplitOptions.RemoveEmptyEntries),
        passkey.IsUserVerified,
        passkey.IsBackupEligible,
        passkey.IsBackedUp,
        attestationObject: [],
        clientDataJson: [])
    {
        Name = passkey.Name,
    };

    public void Dispose()
    {
        // The context belongs to the app's services, which dispose it.
    }
}
