using Microsoft.EntityFrameworkCore;

namespace Ztrata.Data.Tests;

public class User : Model<User>, ISoftDeletes
{
    public required string Name { get; set; }

    public Address? Address { get; set; }

    public List<Post> Posts { get; } = [];

    public List<Note> Notes { get; } = [];

    public DateTime? DeletedAt { get; set; }
}

public class Address
{
    public required string City { get; set; }
}

public class Post : Model<Post, Guid>
{
    public required string Title { get; set; }

    public int UserId { get; set; }
}

/// <summary>Can exist without a user, unlike a post.</summary>
public class Note : Model<Note>
{
    public int? UserId { get; set; }
}

public class TestDb(DbContextOptions<TestDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Post> Posts => Set<Post>();

    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().OwnsOne(user => user.Address);

        // Shows that an app can add filters of its own.
        modelBuilder.Entity<User>().HasQueryFilter("Visible", user => user.Name != "hidden");
    }
}

public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
