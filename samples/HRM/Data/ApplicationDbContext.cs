using HRM.Models;
using Microsoft.EntityFrameworkCore;
using Ztrata.Authentication;

namespace HRM.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
  public DbSet<User> Users => Set<User>();
  public DbSet<Passkey<User, int>> Passkeys => Set<Passkey<User, int>>();
  public DbSet<TwoFactor<User, int>> TwoFactors => Set<TwoFactor<User, int>>();
}
