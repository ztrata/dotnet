# Ztrata.Inertia

Build pages for [Ztrata](https://www.nuget.org/packages/Ztrata) apps with React, Vue or Svelte, without writing an API for them. It uses [Inertia](https://inertiajs.com) 3 and Vite.

## Start a new app

The [`Ztrata.Cli`](https://www.nuget.org/packages/Ztrata.Cli) tool sets up everything, including the frontend:

```sh
ztrata new MyApp --inertia
```

## Add it to an existing app

```sh
dotnet add package Ztrata.Inertia --prerelease
```

Turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseInertia(inertia =>
{
    // Only for React. Vue and Svelte just need options.UseInertia().
    inertia.Vite.Entry = "Resources/app.tsx";
    inertia.Vite.ReactRefresh = true;
}));
```

Then [set up the frontend](https://github.com/ztrata/dotnet#frontend).

## Respond with a page

```csharp
// Routes/Users/Index.cs → /users
using Ztrata.Inertia;

public static class UsersIndex
{
    public static async Task<InertiaResult> Get(IUserRepository users) =>
        Inertia.Render("users/index", new { Users = await users.AllAsync() });
}
```

This shows the component in `Resources/pages/users/index.tsx`. Everything in the props is visible in the browser, so leave out anything private.

Validation errors are sent back to Inertia's forms, and props can be deferred, optional or shared between pages.

See the [full documentation](https://github.com/ztrata/dotnet#inertia-pages).
