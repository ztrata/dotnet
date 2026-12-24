# Ztrata

**Ztrata** is a batteries-included web framework built on ASP.NET Core—a web ecosystem full of delightful tools that are supercharged for developer happiness and productivity.

By replacing runtime reflection with a unified **C# Incremental Source Generator**, Ztrata delivers the expressive, convention-over-configuration developer experience of frameworks like Laravel, Rails, or Next.js—while preserving ASP.NET Core’s raw speed and full **Native AOT** compatibility.

## Core Pillars

- **File-Based Routing (`Routes/`):** Drop a file into `Routes/` (such as `Routes/Users/[Id].cs`), define static HTTP verb handlers (`Get`, `Post`, `Delete`), and Ztrata maps your endpoints at compile time without manual `Map*` calls or attributes.
- **Zero-Boilerplate Auto-DI:** Annotate services with lightweight markers like `[Scoped]`, `[Singleton]`, or `[Transient]`, and Ztrata wires up your dependency injection container automatically at compile time.
- **Built-In Background Queues (`IShouldQueue`):** Implement `IShouldQueue` on any job class to get strongly-typed `.DispatchAsync()` extensions, AOT-safe serialization, and an integrated background worker out of the box.
- **Modern Frontend & SPA Flexibility:** Pair your backend effortlessly with server-rendered HTML/HTMX, single-process **Inertia.js** (Vue, React, Svelte via Vite), or standalone frontends like **Next.js** with auto-generated TypeScript helpers.
- **Delightful CLI (`ztrata`):** Scaffold new projects and generate routes, services, and background jobs in seconds with intuitive commands like `ztrata new` and `ztrata make:route`.

## Quick Start

In `Program.cs`, your entire application bootstraps in two clean lines:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata();

var app = builder.Build();
app.UseZtrata();
app.Run();
```

Define endpoints by creating files in `Routes/`. The file path decides the URL, and the class can have any name:

```csharp
// Routes/Users/Index.cs → /users
namespace MyApp.Routes.Users;

public static class UsersIndex
{
    public static async Task<IResult> Get(IUserRepository repo) =>
        TypedResults.Ok(await repo.AllAsync());
}
```

```csharp
// Routes/Users/[Id].cs → /users/{id:int}
namespace MyApp.Routes.Users;

public static class UserById
{
    public static async Task<IResult> Get(int id, IUserRepository repo)
    {
        var user = await repo.FindAsync(id);
        return user is not null ? TypedResults.Ok(user) : TypedResults.NotFound();
    }
}
```

Register a service by marking its class. It can be injected as itself or as any interface it implements:

```csharp
using Ztrata.DependencyInjection;

[Scoped]
public class UserRepository : IUserRepository
{
    // ...
}
```

**Ztrata** removes the ceremony from building modern .NET web applications—letting you focus on shipping features while keeping compile-time safety and blazing performance.
