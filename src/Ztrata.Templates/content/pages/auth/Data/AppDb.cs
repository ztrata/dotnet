using Microsoft.EntityFrameworkCore;
using Ztrata.Authentication;

namespace ZtrataApp.Data;

public sealed class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Passkey<User, int>> Passkeys => Set<Passkey<User, int>>();
    public DbSet<TwoFactor<User, int>> TwoFactors => Set<TwoFactor<User, int>>();
}
