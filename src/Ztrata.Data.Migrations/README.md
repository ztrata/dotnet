# Ztrata.Data.Migrations

Applies [EF Core migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/) for [Ztrata](https://www.nuget.org/packages/Ztrata) apps, using the app's own connection and settings.

## Install

```sh
dotnet add package Ztrata.Data.Migrations --prerelease
```

It includes [`Ztrata.Data`](https://www.nuget.org/packages/Ztrata.Data). Your app also needs the `Ztrata` package itself, and an EF Core provider for a relational database. There is nothing to register.

## Use

Create and apply migrations with the [`Ztrata.Cli`](https://www.nuget.org/packages/Ztrata.Cli) tool. Creating them also needs `dotnet ef` and the `Microsoft.EntityFrameworkCore.Design` package:

```sh
ztrata make:migration AddPosts
ztrata migrate           # Applies pending migrations
ztrata migrate --seed    # Then runs the seeders
ztrata migrate:status    # Lists applied and pending migrations
```

To undo migrations, or start again with an empty database:

```sh
ztrata migrate:rollback           # Undoes the latest migration
ztrata migrate:rollback --step 3  # Undoes the latest three
ztrata migrate:fresh --seed       # Drops the database, migrates, then runs the seeders
```

**Both can delete data, and neither can bring it back.** In Production, they do nothing unless you pass `--force`.

A published app can do the same without the tool or the .NET SDK. It migrates and exits, without starting the server:

```sh
ZTRATA_COMMAND=migrate dotnet MyApp.dll
```

To migrate whenever the app starts in development, turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .MigrateAtStartup());
```

See the [full documentation](https://github.com/ztrata/dotnet#migrations), which also covers moving from `EnsureCreated()`.
