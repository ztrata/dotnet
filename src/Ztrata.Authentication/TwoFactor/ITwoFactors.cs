namespace Ztrata.Authentication;

/// <summary>Sets up an authenticator and manages single-use recovery codes for a signed-in user.</summary>
public interface ITwoFactors<TUser> where TUser : class
{
    Task<bool> IsEnabledAsync(TUser user);
    Task<AuthResult> BeginSetupAsync(TUser user);
    Task<string?> GetSetupKeyAsync(TUser user);
    Task<AuthResult> ConfirmAsync(TUser user, string code);
    Task<AuthResult> DisableAsync(TUser user);
    Task<string[]?> GetRecoveryCodesAsync(TUser user);
    Task<AuthResult> RegenerateRecoveryCodesAsync(TUser user);
}
