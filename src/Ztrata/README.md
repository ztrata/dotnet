# Ztrata

A batteries-included web framework built on ASP.NET Core. A source generator wires up your routes, services, jobs and validation at compile time, without runtime reflection.

## Install

```sh
dotnet add package Ztrata --prerelease
```

To start a new app instead, use the [`Ztrata.Cli`](https://www.nuget.org/packages/Ztrata.Cli) tool.

## Get started

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata();

var app = builder.Build();
app.UseZtrata();
app.Run();
```

Add a file to `Routes/`, and its path decides the URL:

```csharp
// Routes/Users/[Id].cs → /users/{id:int}
namespace MyApp.Routes.Users;

public static class UserById
{
    public static async Task<IResult> Get(int id, IUserRepository users) =>
        await users.FindAsync(id) is { } user ? TypedResults.Ok(user) : TypedResults.NotFound();
}
```

Mark a class to register it as a service:

```csharp
using Ztrata.DependencyInjection;

[Scoped]
public class UserRepository : IUserRepository
{
    // ...
}
```

## Also included

- **Validation:** .NET's validation attributes on a request body are checked before your handler runs.
- **CSRF protection:** requests from other sites are refused if the app signs users in with cookies.
- **Background jobs:** implement `IShouldQueue`, then call `DispatchAsync`, with a delay to run it later. Add `[Retry]` to run failed jobs again. Metrics and a health check show whether the queue keeps up.
- **Health checks:** mark a class with `[HealthCheck]`, and give it a URL with a `[HealthChecks]` in `Routes/`.
- **Tracing:** any OpenTelemetry tool can show your routes, jobs and refused requests. Add `Ztrata.Telemetry` to turn it on.

## Related packages

- [`Ztrata.Data`](https://www.nuget.org/packages/Ztrata.Data): Entity Framework Core models.
- [`Ztrata.Inertia`](https://www.nuget.org/packages/Ztrata.Inertia): pages in React, Vue or Svelte.
- [`Ztrata.Mail`](https://www.nuget.org/packages/Ztrata.Mail): emails as classes, sent over SMTP.
- [`Ztrata.Queues.Database`](https://www.nuget.org/packages/Ztrata.Queues.Database): background jobs that are kept in the app's database.
- [`Ztrata.Telemetry`](https://www.nuget.org/packages/Ztrata.Telemetry): traces for the Aspire dashboard and other OpenTelemetry tools.

See the [full documentation](https://github.com/ztrata/dotnet#readme).
