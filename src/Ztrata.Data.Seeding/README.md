# Ztrata.Data.Seeding

Model factories and database seeders for [Ztrata](https://www.nuget.org/packages/Ztrata), with fake data from [Bogus](https://github.com/bchavez/Bogus).

## Install

```sh
dotnet add package Ztrata.Data.Seeding --prerelease
```

It includes [`Ztrata.Data`](https://www.nuget.org/packages/Ztrata.Data). Your app also needs the `Ztrata` package itself.

## Factories

Run `ztrata make:factory User`, then fill in the model:

```csharp
using Bogus;
using Ztrata.Data.Seeding;

public class UserFactory : Factory<User>
{
    protected override User Define(Faker fake) => new() { Name = fake.Name.FullName() };
}
```

```csharp
var user = new UserFactory().Make();                                             // Not saved
var ada = await new UserFactory().With(u => u.Name = "Ada").CreateAsync(db);     // Saved
var users = await new UserFactory().CreateManyAsync(db, 50);
```

## Seeders

Implement `IDatabaseSeeder`, and add a `SeedAsync` method that takes the services it needs:

```csharp
using Ztrata.Data.Seeding;

public class UserSeeder : IDatabaseSeeder
{
    public async Task SeedAsync(AppDb db, CancellationToken cancellationToken) =>
        await new UserFactory().CreateManyAsync(db, 50, cancellationToken);
}
```

Then run them with the [`Ztrata.Cli`](https://www.nuget.org/packages/Ztrata.Cli) tool:

```sh
ztrata db:seed             # Every seeder
ztrata db:seed UserSeeder  # Only this one
```

Seeders are found at compile time, so there is nothing to register. The database and its tables must already exist, such as from [`Ztrata.Data.Migrations`](https://www.nuget.org/packages/Ztrata.Data.Migrations).

See the [full documentation](https://github.com/ztrata/dotnet#factories-and-seeders).
