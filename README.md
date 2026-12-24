# Ztrata

**Ztrata** is a batteries-included web framework built on ASP.NET Core—a web ecosystem full of delightful tools that are supercharged for developer happiness and productivity.

By replacing runtime reflection with a unified **C# Incremental Source Generator**, Ztrata delivers the expressive, convention-over-configuration developer experience of frameworks like Laravel, Rails, or Next.js—while preserving ASP.NET Core’s raw speed.

## Core Pillars

- **File-Based Routing (`Routes/`):** Drop a file into `Routes/` (such as `Routes/Users/[Id].cs`), define static HTTP verb handlers (`Get`, `Post`, `Delete`), and Ztrata maps your endpoints at compile time without manual `Map*` calls or attributes.
- **Zero-Boilerplate Auto-DI:** Annotate services with lightweight markers like `[Scoped]`, `[Singleton]`, or `[Transient]`, and Ztrata wires up your dependency injection container automatically at compile time.
- **Built-In Background Queues (`IShouldQueue`):** Implement `IShouldQueue` on any job class, call `.DispatchAsync()`, and the built-in background worker runs it with its services injected.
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

Move slow work out of a request by putting it in a job. Its properties hold the data, and `HandleAsync` takes the services it needs:

```csharp
using Ztrata.Queues;

public record SendWelcomeEmail(int UserId) : IShouldQueue
{
    public async Task HandleAsync(IUserRepository users, IMailer mailer, CancellationToken cancellationToken)
    {
        // ...
    }
}
```

Dispatch it from anywhere you can inject `IQueue`:

```csharp
await new SendWelcomeEmail(user.Id).DispatchAsync(queue);
```

Jobs run one at a time, in order, each in its own service scope. The queue is kept in memory: on a normal shutdown, queued jobs get to finish within the host's shutdown timeout, but they are lost if the process crashes.

A job that throws is logged. To run it again, add `[Retry]`:

```csharp
[Retry(3, delaySeconds: 10)] // Waits 10, 20, then 40 seconds
public record SendWelcomeEmail(int UserId) : IShouldQueue
```

The delay is 5 seconds if you leave it out, and other jobs keep running in the meantime. If the app shuts down during the wait, the job gets one last attempt straight away. A job can fail after doing part of its work, so only retry jobs that are safe to run more than once.

To react once a job has failed for good, give it a `FailedAsync` method. It can take the exception as well as services:

```csharp
public async Task FailedAsync(Exception exception, IAlerts alerts, CancellationToken cancellationToken) =>
    await alerts.SendAsync($"No welcome email for user {UserId}: {exception.Message}", cancellationToken);
```

It is not called for jobs that are cancelled or lost because the app shut down.

## Command Line

Create an app, then add to it from anywhere inside its folder:

```sh
ztrata new MyApp
cd MyApp

ztrata make:route "Users/[Id]" --methods get,delete  # Routes/Users/[Id].cs
ztrata make:service UserRepository                   # Services/UserRepository.cs
ztrata make:job SendWelcomeEmail                     # Jobs/SendWelcomeEmail.cs
```

Routes handle `GET` unless you pass `--methods`. Parameters named `Id`, or ending in `Id`, start out as an `int`, and others as a `string`. Keep the quotes around paths with `[ ]`, since some shells treat brackets as a pattern.

Services are scoped unless you pass `--singleton` or `--transient`. Existing files are left alone unless you pass `--force`.

**Ztrata** removes the ceremony from building modern .NET web applications—letting you focus on shipping features while keeping compile-time safety and blazing performance.
