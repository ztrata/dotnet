using Microsoft.EntityFrameworkCore;
using Ztrata.Data;

namespace Ztrata.Authentication.Tests;

public class User : Authenticatable<User>, ISoftDeletes
{
    public required string Name { get; set; }

    public DateTime? DeletedAt { get; set; }
}

public class Member : Authenticatable<Member, Guid>;

/// <summary>A key without a type converter.</summary>
public readonly record struct StaffId(Guid Value);

public class Staff : Authenticatable<Staff, StaffId>;

public class TestDb(DbContextOptions<TestDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Passkey<User, int>> Passkeys => Set<Passkey<User, int>>();

    public DbSet<TwoFactor<User, int>> TwoFactors => Set<TwoFactor<User, int>>();

    public DbSet<Passkey<Member, Guid>> MemberPasskeys => Set<Passkey<Member, Guid>>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<Staff> Staff => Set<Staff>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Staff>().Property(staff => staff.Id).HasConversion(static id => id.Value, static value => new StaffId(value));
}
