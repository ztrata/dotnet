# Ztrata.Data

Entity Framework Core models for [Ztrata](https://www.nuget.org/packages/Ztrata), with timestamps, soft deletes and route binding.

## Install

Add this package and an [EF Core database provider](https://learn.microsoft.com/ef/core/providers/), such as SQLite:

```sh
dotnet add package Ztrata.Data --prerelease
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
```

## Get started

Inherit from `Model<T>` for an `int` key named `Id`, and `CreatedAt` and `UpdatedAt` dates:

```csharp
using Microsoft.EntityFrameworkCore;
using Ztrata.Data;

public class User : Model<User>, ISoftDeletes
{
    public required string Name { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
}
```

Register the context in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseData<AppDb>(db => db.UseSqlite("Data Source=app.db")));
```

Then save, find and delete models:

```csharp
var user = new User { Name = "Ada" };
await user.SaveAsync(db);

var found = await User.FindAsync(db, user.Id);
var matches = await User.Query(db).Where(u => u.Name.StartsWith("A")).ToListAsync();
await user.DeleteAsync(db); // Sets DeletedAt, as User is ISoftDeletes
```

## Models in routes

Ask for a model in a route, and it is loaded by its key. If there is none, the response is a 404:

```csharp
// Routes/Users/[User].cs → /users/{user:int}
public static class UserByKey
{
    public static User Get(User user) => user;
}
```

## Relationships

Put `[BelongsTo<T>]` on the key of another model to add a foreign key, without a navigation property or `OnModelCreating`:

```csharp
public class Post : Model<Post>
{
    [BelongsTo<User>]
    public int UserId { get; set; }
}
```

In `Routes/Users/[User]/Posts/[Post].cs`, another user's post is then a 404.

To create and update the database's tables, add [`Ztrata.Data.Migrations`](https://www.nuget.org/packages/Ztrata.Data.Migrations). To fill it with fake data, add [`Ztrata.Data.Seeding`](https://www.nuget.org/packages/Ztrata.Data.Seeding).

See the [full documentation](https://github.com/ztrata/dotnet#database-models).
