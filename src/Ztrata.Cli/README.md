# Ztrata.Cli

The command-line tool for [Ztrata](https://www.nuget.org/packages/Ztrata), a web framework built on ASP.NET Core. It creates apps, and adds routes, services, jobs and emails to them.

## Install

```sh
dotnet tool install --global Ztrata.Cli --prerelease
```

## Create an app

```sh
ztrata new MyApp
cd MyApp
dotnet run
```

For an app with [Inertia](https://inertiajs.com) pages, add `--inertia`. It uses React unless you add `vue` or `svelte`, and needs [Node.js](https://nodejs.org) 22.12 or later:

```sh
ztrata new MyApp --inertia vue
cd MyApp
npm install
dotnet watch
```

## Add to an app

Run these from anywhere inside the app's folder:

```sh
ztrata make:route "Users/[Id]" --methods get,delete  # Routes/Users/[Id].cs
ztrata make:service UserRepository                   # Services/UserRepository.cs
ztrata make:job SendWelcomeEmail                     # Jobs/SendWelcomeEmail.cs
ztrata make:mail Welcome                             # Mail/WelcomeMail.cs and Emails/WelcomeEmail.razor
ztrata make:factory User                             # Factories/UserFactory.cs
```

Routes handle `GET` unless you pass `--methods`. Services are scoped unless you pass `--singleton` or `--transient`. Existing files are left alone unless you pass `--force`. `make:mail` needs the [`Ztrata.Mail`](https://www.nuget.org/packages/Ztrata.Mail) package.

## Migrate the database

With the [`Ztrata.Data.Migrations`](https://www.nuget.org/packages/Ztrata.Data.Migrations) package, `ztrata make:migration AddPosts` creates an EF Core migration from the changes to your models, using `dotnet ef`. `ztrata migrate` applies pending migrations, and `ztrata migrate:status` lists them. Add `--seed` to `migrate` to run the seeders afterwards.

`ztrata migrate:rollback` undoes the latest migration, or the latest three with `--step 3`. `ztrata migrate:fresh` drops the database and migrates again, and takes `--seed` too. **Both can delete data, and neither can bring it back.** In Production, they need `--force`.

If more than one `DbContext` has migrations, choose one with `--context`.

## Fill the database

With the [`Ztrata.Data.Seeding`](https://www.nuget.org/packages/Ztrata.Data.Seeding) package, `ztrata db:seed` runs the app's seeders. To run only some of them, add their class names. If the project has more than one target framework, choose one with `--framework`. `make:factory` needs this package too.

See the [full documentation](https://github.com/ztrata/dotnet#command-line).
