# Ztrata

**Ztrata** is a batteries-included web framework built on ASP.NET Core—a web ecosystem full of delightful tools that are supercharged for developer happiness and productivity.

By replacing runtime reflection with a unified **C# Incremental Source Generator**, Ztrata delivers the expressive, convention-over-configuration developer experience of frameworks while preserving ASP.NET Core’s raw speed.

## Core Pillars

- **File-Based Routing (`Routes/`):** Drop a file into `Routes/` (such as `Routes/Users/[Id].cs`), define static HTTP verb handlers (`Get`, `Post`, `Delete`), and Ztrata maps your endpoints at compile time without manual `Map*` calls or attributes.
- **Zero-Boilerplate Auto-DI:** Annotate services with lightweight markers like `[Scoped]`, `[Singleton]`, or `[Transient]`, and Ztrata wires up your dependency injection container automatically at compile time.
- **Built-In Background Queues (`IShouldQueue`):** Implement `IShouldQueue` on any job class, call `.DispatchAsync()`, and the built-in background worker runs it with its services injected.
- **Automatic Validation:** Put standard .NET validation attributes on a request body, and your handler only runs if it is valid.
- **Database Models (`Ztrata.Data`):** Inherit from `Model<T>` for timestamps, soft deletes and Active Record-style methods on top of Entity Framework Core. Ask for a `User` in a route, and it is loaded for you.
- **Authentication (`Ztrata.Authentication`):** Sign users in with a password and a cookie. Users are models, and a route gets who is signed in with `[CurrentUser]`.
- **Mail (`Ztrata.Mail`):** Write each email as a class and a Razor component, and send it over SMTP. In development, emails are saved as files that you can open in a browser.
- **Modern Frontend & SPA Flexibility:** Pair your backend effortlessly with server-rendered HTML/HTMX, single-process **Inertia.js** (React, Vue, Svelte via Vite), or standalone frontends like **Next.js** with auto-generated TypeScript helpers.
- **Delightful CLI (`ztrata`):** Scaffold new projects and generate routes, services, and background jobs in seconds with intuitive commands like `ztrata new` and `ztrata make:route`.

## Examples

- [CRM](samples/CRM) keeps track of companies and their contacts. It demonstrates file-based routes, request validation, and related database models with SQLite.
- [HRM](samples/HRM) is an account management sample built with the React/Inertia pages template. It demonstrates registration, email confirmation, profile settings, and passkeys.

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

With `dotnet watch`, renaming a route file also changes its URL in the running app.

Register a service by marking its class. It can be injected as itself or as any interface it implements:

```csharp
using Ztrata.DependencyInjection;

[Scoped]
public class UserRepository : IUserRepository
{
    // ...
}
```

To resolve a service by one of its base classes, name that class with `BaseType` on `[Scoped]`, `[Singleton]`, or `[Transient]`.

### Validation

Add .NET's [validation attributes](https://learn.microsoft.com/dotnet/api/system.componentmodel.dataannotations) to a request body, or to a route or query parameter. They are checked before your handler runs:

```csharp
using System.ComponentModel.DataAnnotations;

public record CreateUser([Required, MaxLength(100)] string Name, [Required, EmailAddress] string Email);

public static class UsersIndex
{
    public static IReadOnlyList<User> Get(IUserRepository users, [Range(1, 1000)] int page = 1) => users.Page(page);

    public static User Post(CreateUser body, IUserRepository users) => users.Add(body.Name, body.Email);
}
```

If anything is wrong, the response is a 400 that lists the errors by their place in the JSON, such as `email` or `items[0].count`. Nested objects, collections and dictionaries are checked too.

A `string` that isn't in the JSON is null even if its type isn't nullable, so mark it with `[Required]`. That has no effect on numbers and other value types, which are never null. Make those nullable, as in `[Required] int? Age`.

For a rule that needs a service, implement `IShouldValidate` and add a `ValidateAsync` method. Like a job, it takes the services it needs:

```csharp
using Ztrata.Validation;

public record CreateUser([Required, EmailAddress] string Email) : IShouldValidate
{
    public async Task ValidateAsync(ValidationErrors errors, IUserRepository users, CancellationToken cancellationToken)
    {
        if (await users.EmailExistsAsync(Email, cancellationToken))
        {
            errors.Add(nameof(Email), "That email is already in use.");
        }
    }
}
```

It is called once all the attributes have passed. `IValidatableObject` works as well, for rules that don't need to wait for anything.

### Requests from Other Sites

When an app signs users in with a cookie, another site could make their browser send requests as them. Ztrata refuses these requests with a 403 as soon as the app uses ASP.NET Core's cookie authentication. There is nothing to add to forms or pages, including Inertia's.

`UseZtrata()` checks every `POST`, `PUT`, `PATCH` and `DELETE` request, for all of the app's endpoints. This includes login and registration forms, where nobody is signed in yet. It goes by the `Sec-Fetch-Site` header, or `Origin` if the browser doesn't send that. Other apps on the same domain, such as `blog.example.com` for `app.example.com`, count as other sites.

These requests aren't refused:

- Requests with a token in the `Authorization` header, such as a bearer token, and no cookies. With cookies, they are checked, as the app may sign the user in with those instead. Basic and Windows authentication are always checked, because browsers can send those by themselves.
- Requests with neither `Sec-Fetch-Site` nor `Origin`, which come from clients that aren't browsers, such as `curl` or another server.
- `GET` requests, so a `GET` route should never change anything.

To accept requests from any site, such as for a webhook, add `[AllowCrossSite]`. Check who sent the request in another way, such as with a signature:

```csharp
using Ztrata.Security;

public static class PaymentWebhook
{
    [AllowCrossSite]
    public static async Task<IResult> Post(HttpRequest request) { /* ... */ }
}
```

To let one other site send requests as the user, such as a frontend on its own domain, trust its origin. It usually needs a CORS policy as well:

```csharp
builder.AddZtrata(options => options.UseCsrfProtection(csrf => csrf.Trust("https://app.example.com")));
```

`UseCsrfProtection()` also turns the check on for apps that read cookies in their own way, without ASP.NET Core's cookie authentication.

If the app is behind a proxy that handles HTTPS, set up [forwarded headers](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer). Otherwise, the app's address doesn't match `Origin`, and older browsers are refused. If you call `UseAuthentication()` yourself, do so before `UseZtrata()`, so that sign-in providers that send users back with a `POST` still work.

### Background Jobs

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

Jobs run one at a time, in order, each in its own service scope. To run several at once, so that a slow one doesn't hold up the rest, raise the limit:

```csharp
builder.AddZtrata(options => options.UseQueue(queue => queue.Concurrency = 4));
```

With more than one, jobs may not run or finish in the order they were dispatched. Jobs waiting for a delay or a retry don't count towards the limit.

To run a job later, add a delay:

```csharp
await new SendReminder(user.Id).DispatchAsync(queue, delay: TimeSpan.FromMinutes(10));
```

It runs once the delay has passed, or later if the queue is busy. Other jobs keep running in the meantime. With `[Retry]`, the delays between attempts start after the first one.

**Delayed jobs in memory are lost when the app stops**, even on a normal shutdown. Those that aren't due by then are dropped instead of run early, and the number is logged. If they have to survive a restart or a deployment, [store them in the database](#storing-jobs-in-the-database).

The queue is kept in memory: on a normal shutdown, queued jobs get to finish within the host's shutdown timeout, but they are lost if the process crashes.

A job that throws is logged. To run it again, add `[Retry]`:

```csharp
[Retry(3, delay: 10)] // Waits 10, 20, then 40 seconds
public record SendWelcomeEmail(int UserId) : IShouldQueue
```

The delay is 5 seconds if you leave it out, and other jobs keep running in the meantime. If the app shuts down during the wait, the job gets one last attempt straight away. A job can fail after doing part of its work, so only retry jobs that are safe to run more than once.

To react once a job has failed for good, give it a `FailedAsync` method. It can take the exception as well as services:

```csharp
public async Task FailedAsync(Exception exception, IAlerts alerts, CancellationToken cancellationToken) =>
    await alerts.SendAsync($"No welcome email for user {UserId}: {exception.Message}", cancellationToken);
```

It is not called for jobs that are cancelled or lost because the app shut down.

#### Storing Jobs in the Database

To keep jobs when the app crashes or restarts, or to share them between servers, add the `Ztrata.Queues.Database` package. It stores them through one of your app's [contexts](#database-models), in SQLite, PostgreSQL or SQL Server:

```csharp
using Ztrata.Queues;

builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .UseQueue()
    .WithDatabase<AppDb>());
```

This adds the tables `QueuedJobs` and `FailedJobs` to the context. Create them with a [migration](#migrations), such as `ztrata make:migration AddQueue`.

`DispatchAsync` stores a job straight away, whatever happens to your other changes. To save both or neither, add the job to the context instead. It is queued when the changes are saved or, in a transaction, once that is committed. If it is rolled back, the job never runs:

```csharp
db.Orders.Add(order);
db.AddJob(new NotifyWarehouse(order.Number));
await db.SaveChangesAsync();
```

`AddJob` takes a `delay` as well, counted from when you call it.

Servers that use the same database share its jobs. To keep slow work away from your web servers, turn off their workers, and run the same app elsewhere with them on:

```csharp
options.UseQueue(queue => queue.RunJobs = false)
```

A server starts the jobs that it dispatched itself straight away. It checks for those of others every 5 seconds, or as often as you set in `PollInterval`. Servers use their own clocks to tell when a job is due, so keep those in sync.

Jobs that failed for good move to `FailedJobs`, with their data, exception, number of attempts and time. **These can hold private data**, such as the links in an email, so protect the table as you would the rest of your data. They are kept forever unless you set a limit:

```csharp
.WithDatabase<AppDb>(queue => queue.KeepFailedJobsFor = TimeSpan.FromDays(30))
```

In SQL Server, turn on `READ_COMMITTED_SNAPSHOT` unless EF Core created the database, which does so itself. Without it, the queue waits for any open transaction that has added a job.

What the next section says about drivers that store jobs is also true for this one.

#### Storing Jobs Elsewhere

To store jobs in another way, register your own `IQueueDriver`:

```csharp
builder.Services.AddSingleton<IQueueDriver, MyDriver>();
```

With a driver that stores jobs:

- **Jobs can run more than once**, even without `[Retry]`. If a server stops while it runs a job, another one runs it again. Write jobs so that they are safe to repeat.
- A running job is reserved for one minute at a time, which is extended until it finishes. Change this with `queue.Reservation`.
- Jobs are stored as JSON, so their data must be the same after it is written and read back. If it isn't, dispatching the job fails. Examples are a property with a private setter, or one declared as `object` or a base class that holds another type.
- On shutdown, running jobs get to finish. Waiting jobs, delayed jobs and retries stay in the queue.
- A stored job that the app doesn't know or can't read is logged and marked as failed. Its `FailedAsync` isn't called. If servers share a queue, deploy a new job to all of them before any of them dispatches it.

`EnqueueAsync` gets the delay of each job, which is zero for most. A driver must not return the job from `ClaimAsync` until the delay has passed. After that, jobs that were never tried are claimed in the order they became due, not the order they were added.

A driver can also report how many jobs are waiting, for [metrics and the health check](#monitoring-the-queue). To do so, implement `GetBacklogAsync`, and set `Waited` on the claims it returns.

Jobs are stored under the full name of their class. To rename or move a class without stranding jobs that are already queued, give it a name that stays the same:

```csharp
[JobName("send-welcome-email")]
public record SendWelcomeEmail(int UserId) : IShouldQueue
```

#### Monitoring the Queue

An app can look fine while its emails are hours late. Ztrata reports how the queue is doing through .NET's own metrics, which Prometheus, Grafana and other tools can show. Add the `Ztrata.Telemetry` package, and turn them on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseMetrics(metrics => metrics.AddOtlpExporter()));
```

This also includes ASP.NET Core's own metrics of requests. For anything else, such as another exporter, `metrics.Configure(...)` gives you OpenTelemetry's own builder.

If the app already has an exporter, as with Aspire's `ServiceDefaults`, call `options.UseMetrics()` without adding another. If you set up OpenTelemetry yourself, you don't need the package: add `AddMeter("Ztrata*")` to your own metrics. To look at them without any setup, run `dotnet-counters monitor --name <app> --counters Ztrata`.

| Metric | Type | What it measures |
|---|---|---|
| `messaging.client.sent.messages` | Counter | Jobs that were dispatched. Those that couldn't be queued have an `error.type`. |
| `messaging.process.duration` | Histogram, in seconds | How long each attempt took. Its count is the number of attempts, by `ztrata.job.result`. |
| `ztrata.job.wait_time` | Histogram, in seconds | How long jobs were due before they started. The delay before the first attempt or a retry doesn't count. |
| `ztrata.queue.running_jobs` | Up-down counter | Jobs that this server is running. |
| `ztrata.queue.waiting_jobs` | Gauge | Jobs that are due but haven't started. |
| `ztrata.queue.oldest_job.wait_time` | Gauge, in seconds | How long the oldest of those has been due. |

The first three have the type of job in `ztrata.job.name`. The results are the same as in [traces](#tracing): `succeeded` and `failed` count jobs that have finished, and `retrying` counts attempts that will be followed by another. Nothing else about a job is included, apart from the type of the exception if it failed, in `error.type`.

The last two depend on the driver. If servers share a queue, each of them reports all of its waiting jobs, so take the highest value instead of adding them up. A driver that has to ask a database can be one collection behind.

This Prometheus alert fires if jobs have been waiting for more than ten minutes:

```yaml
groups:
  - name: queue
    rules:
      - alert: QueueIsBehind
        expr: max by (job) (ztrata_queue_oldest_job_wait_time_seconds) > 600
        for: 2m
        annotations:
          summary: "Jobs in {{ $labels.job }} have been waiting for {{ $value | humanizeDuration }}."
```

For jobs that failed for good, use `increase(messaging_process_duration_seconds_count{ztrata_job_result="failed"}[10m]) > 0`.

There is also a health check, which reports a problem if the oldest job has been due for longer than a limit, or if the queue's worker has stopped. A driver that fails, or doesn't answer within ten seconds, is a problem too. The limit is five minutes if you leave it out:

```csharp
using Ztrata.Queues;

builder.AddZtrata(options => options
    .UseQueue()
    .WithHealthChecks(url: "/health/queue", maxWait: TimeSpan.FromMinutes(10)));
```

The URL only responds with this check, and anyone can request it. To restrict it, or to combine it with other checks, leave out `url` and add a [health route](#health-checks) for `queue`.

**Don't use it to restart servers**, such as in a liveness probe of Kubernetes. A restart doesn't make a busy queue any faster: it interrupts the jobs that are running, and can lose those in memory. It shouldn't decide whether a server gets requests either, as every server that shares the queue would be taken out at once. Use `/health/queue` to alert someone, and point probes at a health route that leaves the queue out.

### Health Checks

To let monitoring find out whether the app works, mark a class that implements ASP.NET Core's `IHealthCheck`. Its constructor can take services:

```csharp
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Ztrata.Health;

[HealthCheck("payments")]
public class PaymentsCheck(IPaymentClient payments) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken) =>
        await payments.PingAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
}
```

Then give it a URL with a file in `Routes/`. The class has no methods, only `[HealthChecks]` with the names of the checks to run:

```csharp
// Routes/Health/Payments.cs → /health/payments
using Ztrata.Health;

[HealthChecks("payments")]
public static class PaymentsHealth;
```

```csharp
// Routes/Health/Index.cs → /health
[HealthChecks(Except = ["queue"])]
public static class Health;
```

Without any names, it runs every check. Checks from other packages work too, such as those added with `builder.Services.AddHealthChecks()`. If there is no check with a name, the app doesn't start, as a typo would otherwise look like good health.

The response is `Healthy` or `Degraded` with status 200, or `Unhealthy` with status 503. It doesn't say which check failed, but the log does. Other attributes work as on any route, such as `[Authorize]`.

## Database Models

Add the `Ztrata.Data` package and an [EF Core database provider](https://learn.microsoft.com/ef/core/providers/), then inherit from `Model<T>`. That gives the class an `int` key named `Id`, and `CreatedAt` and `UpdatedAt` dates that are set when it is saved. For another type of key, use `Model<User, Guid>`.

```csharp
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

Then create its tables with a [migration](#migrations):

```sh
ztrata make:migration Initial
ztrata migrate
```

Models work with an ordinary `DbContext`, so LINQ queries are the same as ever:

```csharp
var user = new User { Name = "Ada" };
await user.SaveAsync(db);

var found = await User.FindAsync(db, user.Id);
var matches = await User.Query(db).Where(u => u.Name.StartsWith("A")).ToListAsync();
await user.DeleteAsync(db);
```

`SaveAsync` and `DeleteAsync` save every change in the context, just like `SaveChangesAsync`.

### Relationships

Put `[BelongsTo<T>]` on a property that holds the key of another model:

```csharp
public class Post : Model<Post>
{
    [BelongsTo<User>]
    public int UserId { get; set; }

    public required string Title { get; set; }
}
```

This adds a foreign key to the database, without a navigation property or any code in `OnModelCreating`. Use `int?` if a post can exist without a user. Both models must be in the `DbContext`.

Navigation properties and `OnModelCreating` work as usual too. If you configure the same key in `OnModelCreating`, that is used instead.

### Models in Routes

Name a route file after a parameter that is a model, and Ztrata loads it by its key. If there is no such model, the response is a 404 and your handler isn't called:

```csharp
// Routes/Users/[User].cs → /users/{user:int}
public static class UserByKey
{
    public static User Get(User user) => user;
}
```

Declare it as `User?` to get null instead of a 404. If the file is named `[Id].cs`, use `[FromRoute(Name = "id")] User user`.

When a path has several models, each must belong to the one before it. In `Routes/Users/[User]/Posts/[Post].cs`, another user's post is a 404. Ztrata uses the relationship in your `DbContext`, whether that is a foreign key on either model or many-to-many.

If the two models aren't related, or are related in more than one way, the request fails with an error rather than skip the check. Mark the parameter with `[Unscoped]` to load it by its key alone, and do any checks yourself:

```csharp
public static Post Get(User user, [Unscoped] Post post) => post;
```

Only models are checked. With `Get(int userId, Post post)`, comparing `post.UserId` is up to you. This also doesn't decide who may see a model, so keep using `[Authorize]` and your own checks for that.

### Soft Deletes

Deleting a model that is `ISoftDeletes` sets `DeletedAt` and keeps its row. Queries and routes no longer find it, unless you ask:

```csharp
var everyone = await User.Query(db).WithDeleted().ToListAsync();
await user.RestoreAsync(db);
await user.ForceDeleteAsync(db); // Deletes the row
```

Related models are left alone. `db.Remove(user)` is a soft delete too, but throws if it would have deleted or unlinked related models that are loaded.

EF Core's bulk methods, `ExecuteUpdateAsync` and `ExecuteDeleteAsync`, go straight to the database: they don't set timestamps, and they really delete. Any query filters you add to a soft-deleted model need a name, as in `HasQueryFilter("Tenant", ...)`.

### Migrations

Add the `Ztrata.Data.Migrations` package to create and update the database's tables with [EF Core migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/). There is nothing to register. Creating migrations needs EF Core's own tool and design package:

```sh
dotnet add package Ztrata.Data.Migrations --prerelease
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet tool install --global dotnet-ef
```

Create a migration whenever your models change, then apply it:

```sh
ztrata make:migration Initial

ztrata migrate           # Applies pending migrations
ztrata migrate --seed    # Then runs the seeders
ztrata migrate:status    # Lists applied and pending migrations
```

`make:migration` lists the files it created, and warns if the migration could lose data, so review those before you apply them. If your models haven't changed, it creates nothing. Add `--empty` to write a migration by hand, such as one that changes data.

`migrate` uses your app's own connection and settings, and lists what it applied. If a migration fails, the error names it, and the ones before it stay applied. `migrate:status` changes nothing, and also warns if your models have changes without a migration.

If your app has more than one `DbContext`, choose one with `--context AppDb`. `migrate` and `migrate:status` only need it if more than one has migrations. As with `db:seed`, choose a target framework with `--framework` if your project has more than one.

#### Undoing Migrations

> [!WARNING]
> Both of these commands can delete data, and neither can bring it back. Undoing a migration that added a table or column deletes what is in it, and `migrate:fresh` deletes everything in the database. In Production, they do nothing unless you pass `--force`.

```sh
ztrata migrate:rollback           # Undoes the latest migration
ztrata migrate:rollback --step 3  # Undoes the latest three
ztrata migrate:fresh              # Drops the database, then migrates
ztrata migrate:fresh --seed       # Then runs the seeders
```

`migrate:rollback` runs the `Down` method of each migration, starting with the latest, and lists what it undid. The files are kept, so you can change a migration and apply it again. A `--step` larger than the number of applied migrations undoes all of them. If a migration can't be undone, the error names it, and the ones that were already undone stay that way.

It undoes nothing if one of the migrations isn't in your app, such as one from another branch, or if an older migration is still pending, since EF Core would apply that one. Run `ztrata migrate` first in that case.

`migrate:fresh` names the database that it dropped. It drops all of it, including the tables of any other `DbContext` that uses the same database. The app's connection needs permission to drop and create databases. Nothing is dropped if your models have changes without a migration, or if `--seed` can't find any seeders.

Both take `--context` and `--framework`, as `migrate` does.

#### Migrating at Startup

To migrate whenever the app starts in development, turn it on in `Program.cs`. It does nothing in other environments, where a bad migration could stop every server from starting:

```csharp
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .MigrateAtStartup());
```

#### Deploying

A published app can migrate its database without the `ztrata` tool or the .NET SDK. Set `ZTRATA_COMMAND` for a single run, before you start the new version. The app migrates and exits, with a code other than 0 if it failed:

```sh
ZTRATA_COMMAND=migrate dotnet MyApp.dll
```

Don't set it for the app itself, which would then migrate and exit instead of starting. Options go in `ZTRATA_COMMAND_ARGUMENTS` as a JSON array, such as `["--context", "AppDb"]`.

Migrating works in Production without `--force`. With `--seed`, the seeders still need it, or `ZTRATA_COMMAND_FORCE=1` in a published app. This is checked before anything is migrated.

#### Moving from EnsureCreated

`EnsureCreated()` makes tables without recording a migration, so the first migration fails because they already exist. Remove the call, and create the first migration with `ztrata make:migration Initial`. If you don't need the data, delete the database and run `ztrata migrate`.

To keep the data, back it up, and mark the first migration as applied instead of running it:

1. Create the migration while your models still match the database.
2. Run `dotnet ef migrations script`. In the SQL that it prints, find the statements that create `__EFMigrationsHistory` and insert a row into it.
3. Run only those two on the database.
4. Check that `ztrata migrate:status` lists the migration as applied.

### Factories and Seeders

Add the `Ztrata.Data.Seeding` package to fill a database with fake data. A factory makes models, using [Bogus](https://github.com/bchavez/Bogus) for names, dates and so on. Create one with `ztrata make:factory User`, then fill in the model:

```csharp
using Bogus;
using Ztrata.Data.Seeding;

public class UserFactory : Factory<User>
{
    protected override User Define(Faker fake) => new() { Name = fake.Name.FullName() };

    public UserFactory Deleted() => (UserFactory)With(user => user.DeletedAt = DateTime.UtcNow);
}
```

`Make` and `MakeMany` only create models, while `CreateAsync` and `CreateManyAsync` also save them, along with every other change in the context:

```csharp
var user = new UserFactory().Make();
var ada = await new UserFactory().With(u => u.Name = "Ada").CreateAsync(db);
var deleted = await new UserFactory().Deleted().CreateManyAsync(db, 10);
```

`With` returns a changed copy, so a factory can be reused. Use `With((user, fake) => ...)` for more fake data, and `WithSeed(1)` to get the same data every time.

A seeder decides what goes in the database. Like a job, it takes the services it needs:

```csharp
using Ztrata.Data.Seeding;

[SeedOrder(1)] // After seeders without a number, which count as 0
public class PostSeeder : IDatabaseSeeder
{
    public async Task SeedAsync(AppDb db, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstAsync(cancellationToken);
        await new PostFactory().With(post => post.UserId = user.Id).CreateManyAsync(db, 20, cancellationToken);
    }
}
```

```sh
ztrata migrate             # Creates the tables
ztrata db:seed             # Every seeder
ztrata db:seed PostSeeder  # Only this one
```

This builds your app and runs its `Program.cs`, but seeds the database instead of starting the server. The tables must already exist, such as from [`ztrata migrate`](#migrations), and jobs that a seeder dispatches are not run, unless they are [stored](#storing-jobs-in-the-database) for the app to run later. Seeders add to what is there, so running them twice adds everything twice. If one fails, what was saved before it stays.

If your project has more than one target framework, choose one with `--framework net10.0`.

In Production, `db:seed` does nothing unless you pass `--force`. The environment comes from `launchSettings.json`, as with `dotnet run`.

In tests, call `await app.Services.SeedDatabaseAsync()`.

## Authentication

Add the `Ztrata.Authentication` package to sign users in with an email, a password and a cookie. Users are ordinary [models](#database-models), and ASP.NET Core Identity takes care of passwords, locked accounts and tokens.

Inherit from `Authenticatable<T>` instead of `Model<T>`, or from `Authenticatable<User, Guid>` for another type of key:

```csharp
using Ztrata.Authentication;

public class User : Authenticatable<User>
{
    public required string Name { get; set; }
}
```

Turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .UseAuthentication<User>()); // Or UseAuthentication<User, Guid>()
```

Then add the new columns with a [migration](#migrations):

```sh
ztrata make:migration AddAuthentication
ztrata migrate
```

If the table already has users, edit the migration before you apply it. Each user needs an `Email`, the same in upper case in `NormalizedEmail`, and their own random `SecurityStamp` and `ConcurrencyStamp`. The unique index can only be added after that.

Emails are unique whatever their case, and the database enforces it. A soft-deleted user keeps theirs.

`Email` and `EmailConfirmed` are in the user's JSON, and so are your own properties. The password's hash and the other private fields aren't. If other people can see a user, respond with only what they may see.

### Signing In

Inject `IAuthenticator<User>` to register users, and to sign them in and out:

```csharp
// Routes/Register.cs → /register
public record Registration([Required] string Name, [Required] string Email, [Required] string Password);

public static class Register
{
    public static async Task<IResult> Post(Registration body, IAuthenticator<User> auth)
    {
        var user = new User { Name = body.Name, Email = body.Email };
        var result = await auth.RegisterAsync(user, body.Password);
        if (!result.Succeeded)
        {
            return result;
        }

        await auth.SignInAsync(user);
        return TypedResults.Redirect("/dashboard");
    }
}
```

```csharp
// Routes/Login.cs → /login
public record Credentials([Required] string Email, [Required] string Password, bool Remember);

public static class Login
{
    public static async Task<IResult> Post(Credentials body, IAuthenticator<User> auth)
    {
        var result = await auth.SignInAsync(body.Email, body.Password, body.Remember);
        return result.Succeeded ? TypedResults.Redirect("/dashboard") : result;
    }
}
```

A result that you return responds with its errors in the same way as [validation](#validation), so they are also in `form.errors` on [Inertia pages](#forms).

`SignOutAsync()` signs the user out in this browser. `ChangePasswordAsync(user, current, new)` signs them out everywhere else. Anything else that changes the password signs them out everywhere, such as [resetting it](#resetting-passwords), or Identity's `UserManager<User>`, which you can inject for whatever Ztrata doesn't do.

The user is loaded for every request with the cookie. If they were deleted or soft-deleted, or their password was changed, they are signed out at once.

### The Current User

Put `[CurrentUser]` on a parameter to get who is signed in:

```csharp
// Routes/Dashboard.cs → /dashboard
public static class Dashboard
{
    [Authorize]
    public static InertiaResult Get([CurrentUser] User user) =>
        Inertia.Render("dashboard", new { user.Name });
}
```

If nobody is signed in, pages redirect to `/login`, and other requests get a 401. A page is a request that accepts HTML, or one from Inertia. The address of the page is in `ReturnUrl`. Only send users back with `TypedResults.LocalRedirect(returnUrl)`, which refuses other sites.

`[CurrentUser]` does this without `[Authorize]` too. For a route that doesn't need a user, make it nullable, as in `[CurrentUser] User? user`.

### Resetting Passwords

`IAccountLinks<User>` emails links to users, and handles them. It needs [mail](#mail), and the app's address for the links to start with:

```csharp
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .UseAuthentication<User>()
    .UseMail());
```

```json
{ "Mail": { "BaseUrl": "https://example.com" } }
```

The address is never taken from the request. Its `Host` header can be forged, and the link would then give its token to another site.

A user who forgot their password asks for a link with their email:

```csharp
// Routes/Forgot-Password.cs → /forgot-password
public record ForgottenPassword([Required] string Email);

public static class ForgotPassword
{
    public static async Task<IResult> Post(ForgottenPassword body, IAccountLinks<User> links)
    {
        var result = await links.SendPasswordResetAsync(body.Email);
        return result.Succeeded ? TypedResults.Redirect("/check-your-inbox") : result;
    }
}
```

Password reset links go to confirmed addresses. The request returns the same response for confirmed, unconfirmed, and unknown addresses. Say something like "If your email is confirmed, we'll send you a link".

The link opens `/reset-password?token=...`. Make a page there with a field for the new password, which sends it along with the token:

```csharp
// Routes/Reset-Password.cs → /reset-password
public record PasswordReset([Required] string Token, [Required] string NewPassword);

public static class ResetPassword
{
    public static async Task<IResult> Post(PasswordReset body, IAccountLinks<User> links)
    {
        var result = await links.ResetPasswordAsync(body.Token, body.NewPassword);
        return result.Succeeded ? TypedResults.Redirect("/login") : result;
    }
}
```

This signs the user out everywhere. A link works once, for an hour, and not after the password or email has changed. If it doesn't work, the error is for `Token`. A [locked account](#wrong-passwords) stays locked until its time is up.

### Confirming Emails

Send a link after a user has registered, or when they ask for another one:

```csharp
await links.SendEmailConfirmationAsync(user);
```

It opens `/confirm-email?token=...`, and works for a day. Make a page there with a button that sends the token in a `POST`, as some mail servers open links to check them:

```csharp
// Routes/Confirm-Email.cs → /confirm-email
public record EmailConfirmation([Required] string Token);

public static class ConfirmEmail
{
    public static async Task<IResult> Post(EmailConfirmation body, IAccountLinks<User> links)
    {
        var result = await links.ConfirmEmailAsync(body.Token);
        return result.Succeeded ? TypedResults.Redirect("/dashboard") : result;
    }
}
```

Users can sign in before they have confirmed their email. For routes that need it, use `[RequireConfirmedEmail]` instead of `[Authorize]`:

```csharp
[RequireConfirmedEmail]
public static class Projects
```

Pages then redirect to `/confirm-email` without a token, where you can offer to send another link. Other requests get a 403.

To change an email, ask for the password too:

```csharp
var result = await links.SendEmailChangeAsync(user, body.Email, body.CurrentPassword);
```

The new address gets a link to the same page, and the old one is told about it. The user keeps the old email until the link is used, and is then signed out everywhere but in that browser. Changing or resetting the password cancels the link.

Don't set `user.Email` yourself for this, as nothing would be confirmed or sent.

### Account Emails

There are defaults for all of these emails. To replace some of them, inherit from `AccountMails<User>`:

```csharp
using Ztrata.DependencyInjection;

[Scoped(BaseType = typeof(AccountMails<User>))]
public class MyAccountMails : AccountMails<User>
{
    public override Mailable ResetPassword(User user, AccountLink link) => new ResetMail(user, link);
}

public class ResetMail(User user, AccountLink link) : Mailable
{
    protected override void Build(MailBuilder mail) => mail
        .To(link.Email, user.Name)
        .Subject("Choose a new password")
        .Text($"Hello {user.Name}! Choose a new password: {link.Url}");
}
```

The others are `ConfirmEmail` and `EmailChanging`. Send a link to `link.Email`, and not to `user.Email`, which can still be the old one.

Links are created and sent in a [job](#background-jobs), and tried again as often as [queued emails](#queued-emails). Jobs only hold addresses, the user's key and, for a new email, their security stamp. The links themselves are never stored in the queue. If servers share a queue, deploy this version to all of them before you use `IAccountLinks`.

Links are encrypted with the same [keys](#keeping-users-signed-in) as the cookie, so they stop working if those are lost.

In tests, [`FakeMail()`](https://www.nuget.org/packages/Ztrata.Mail) records the emails with links in `Sent`, but only once their job has run. The one that tells the old address is in `Queued`.

### Passkeys

Users can sign in with a passkey, such as a fingerprint, a face or a security key, instead of a password. Add a table for them to your `DbContext`, and then a [migration](#migrations):

```csharp
public DbSet<Passkey<User, int>> Passkeys => Set<Passkey<User, int>>(); // The type of the user's key
```

Set the domain that passkeys belong to in `Program.cs`. Otherwise, it is taken from the request's `Host` header. Passkeys stop working if the domain changes, so choose the one you want to keep:

```csharp
if (!builder.Environment.IsDevelopment())
{
    builder.Services.Configure<IdentityPasskeyOptions>(passkeys => passkeys.ServerDomain = "example.com");
}
```

Adding a passkey takes two requests, both from the same browser. The first gets options for the browser, and the second sends back the passkey that it made:

```csharp
// Routes/Passkeys/Options.cs → /passkeys/options
[RequireRecentLogin]
public static class Options
{
    public static Task<PasskeyOptions> Post([CurrentUser] User user, IPasskeys<User> passkeys) =>
        passkeys.GetCreationOptionsAsync(user);
}
```

```csharp
// Routes/Passkeys/Index.cs → /passkeys
public record NewPasskey([Required, MaxLength(100)] string Name, JsonElement Credential);

[RequireRecentLogin]
public static class Index
{
    public static Task<AuthResult> Post(NewPasskey body, [CurrentUser] User user, IPasskeys<User> passkeys) =>
        passkeys.AddAsync(user, body.Credential, body.Name);
}
```

```ts
const post = (url: string, body = {}) =>
    fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

const options = await (await post('/passkeys/options')).json();
const credential = await navigator.credentials.create({
    publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options),
});
await post('/passkeys', { name: 'My laptop', credential: credential.toJSON() });
```

Signing in works the same way, with `GetRequestOptionsAsync()` and `SignInAsync(credential)` on the server, and `parseRequestOptionsFromJSON` and `navigator.credentials.get` in the browser. Users don't have to enter their email.

`ListAsync(user)`, `RenameAsync(user, id, name)` and `RemoveAsync(user, id)` are for a page where users manage their passkeys. A passkey can't be removed if it is the user's only way to sign in.

Browsers only allow passkeys over HTTPS, or on `localhost`. The [HRM sample](samples/HRM) has all of the routes and pages.

### Requiring a Recent Login

Put `[RequireRecentLogin]` on routes that change how users sign in, or that do something else you want to be sure about. It includes `[Authorize]`, and only lets in users who signed in within the last 15 minutes:

```csharp
[RequireRecentLogin]
public static class Security
```

Pages then redirect to `/confirm-password`, with the address of the page in `ReturnUrl`. Other requests get a 403. Make a page there that asks for the password again:

```csharp
// Routes/Confirm-Password.cs → /confirm-password
public record LoginConfirmation([Required] string Password, string? ReturnUrl);

[Authorize]
public static class ConfirmPassword
{
    public static async Task<IResult> Post(LoginConfirmation body, [CurrentUser] User user, IAuthenticator<User> auth)
    {
        var result = await auth.ConfirmLoginAsync(user, body.Password);
        return result.Succeeded ? TypedResults.LocalRedirect(body.ReturnUrl ?? "/") : result;
    }
}
```

To confirm with a passkey instead, get options with `GetRequestOptionsAsync(user)`, and call `ConfirmLoginAsync(user, credential)` on `IPasskeys<User>`.

### Wrong Passwords

Five wrong passwords lock the account for five minutes. Someone can also try 20 times a minute from one IP address, and 20 times a minute for one email. After that, the response is a 429. Each server counts these attempts on its own.

A wrong email, a wrong password and a locked account all give the same answer, and take about as long. Otherwise, anyone could find out who has an account. Registering does tell that an email is in use, and so does changing an email.

Links to reset a password or confirm an email can be asked for 5 times an hour with one email. Asking also counts towards the limit of the IP address.

If the app is behind a proxy, set up [forwarded headers](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer). Otherwise, all users seem to have the proxy's address, and share its limit.

### Authentication Settings

```csharp
options.UseAuthentication<User>(auth => auth.RememberFor = TimeSpan.FromDays(90));
```

| Option | Default | |
|---|---|---|
| `LoginPath` | `/login` | The page to sign in on. |
| `RememberFor` | 30 days | How long users who are remembered stay signed in after their last visit. For others, it is a day, or until they close the browser. |
| `AttemptsPerMinute` | `20` | For each IP address, and for each email. |
| `EmailsPerHour` | `5` | How often links can be asked for with one email. |
| `ResetPasswordPath` | `/reset-password` | The page that links to reset a password open. |
| `ConfirmEmailPath` | `/confirm-email` | The page that links to confirm an email open. |
| `ResetLinksLastFor` | 1 hour | |
| `ConfirmationLinksLastFor` | 1 day | |
| `ConfirmLoginPath` | `/confirm-password` | The page to confirm a login on, for `[RequireRecentLogin]`. |
| `RecentLoginsLastFor` | 15 minutes | How long after signing in users can open routes with `[RequireRecentLogin]`. |

Passwords need at least 8 characters. To change that, or when accounts are locked, configure Identity after `AddZtrata`:

```csharp
builder.Services.Configure<IdentityOptions>(identity => identity.Password.RequiredLength = 12);
```

Outside development, browsers only send the cookie over HTTPS.

### Keeping Users Signed In

The cookie is encrypted with ASP.NET Core's [data protection keys](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview). If those are lost, everyone is signed out. This happens whenever a container is replaced, unless you keep the keys somewhere else. Servers that share users also need to share the keys, and a name:

```csharp
builder.Services.AddDataProtection()
    .SetApplicationName("my-app")
    .PersistKeysToFileSystem(new DirectoryInfo("/var/my-app/keys"));
```

Anyone who can read the keys can sign in as any user, so protect them as you would a password.

### Signing In During Tests

```csharp
using Ztrata.Authentication.Testing;

var client = factory.CreateClient();
await client.SignInAsync(factory.Services, user); // A user that is saved
```

## Inertia Pages

Add the `Ztrata.Inertia` package to build pages with React, Vue or Svelte, without writing an API for them. It works with [Inertia](https://inertiajs.com) 3. To start a new app, run `ztrata new MyApp --inertia`, which uses React. For another framework, add `vue` or `svelte` to the end. It has everything below already set up.

In an existing app, turn it on in `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.AddZtrata(options => options.UseInertia(inertia =>
{
    inertia.Vite.Entry = "Resources/app.tsx";
    inertia.Vite.ReactRefresh = true; // Updates pages as you edit them
}));

var app = builder.Build();
app.UseZtrata();
app.Run();
```

Vue and Svelte don't need those two options, just `options.UseInertia()`. Their entry file is `Resources/app.ts`.

`UseInertia()` also serves the files in `wwwroot`, which is where the built frontend goes, so you don't need `app.UseStaticFiles()`. To change how files are served, such as their cache headers, configure `StaticFileOptions`.

A route then responds with a component and its props:

```csharp
// Routes/Users/Index.cs → /users
using Ztrata.Inertia;

public static class UsersIndex
{
    public static async Task<InertiaResult> Get(IUserRepository users) =>
        Inertia.Render("users/index", new { Users = await users.AllAsync() });

    public static async Task<IResult> Post(CreateUser body, IUserRepository users)
    {
        await users.AddAsync(body.Name, body.Email);
        return TypedResults.Redirect("/users");
    }
}
```

Prop names follow your JSON settings, so `Users` is `users` in the component. Everything in the props is visible in the browser, so don't pass a whole model if part of it is private.

### Frontend

For React, run `npm install react react-dom @inertiajs/react` and `npm install -D vite @vitejs/plugin-react typescript @types/node @types/react @types/react-dom` in the project's folder, with `"type": "module"` in `package.json`, and `"dev": "vite"` in its `scripts`. Copy `vite.bridge.ts` from a new app, and add the three files below. For Vue or Svelte, copy all of these from a new app.

```ts
// vite.config.ts
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import bridge from './vite.bridge.ts'

export default defineConfig(({ command }) => ({
  plugins: [react(), bridge()],
  base: command === 'build' ? '/build/' : '/',
  publicDir: false,
  build: {
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    manifest: 'manifest.json',
    rolldownOptions: { input: 'Resources/app.tsx' },
  },
}))
```

```tsx
// Resources/app.tsx
import { createRoot } from 'react-dom/client'
import { createInertiaApp, type ResolvedComponent } from '@inertiajs/react'

createInertiaApp({
  resolve: name => import.meta.glob<ResolvedComponent>('./pages/**/*.tsx')[`./pages/${name}.tsx`](),
  setup({ el, App, props }) {
    createRoot(el).render(<App {...props} />)
  },
})
```

```jsonc
// tsconfig.json
{
  "compilerOptions": {
    "target": "ES2023",
    "lib": ["ES2023", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "bundler",
    "types": ["vite/client", "node"],
    "jsx": "react-jsx",
    "strict": true,
    "noEmit": true,
    "skipLibCheck": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "allowImportingTsExtensions": true
  },
  "include": ["Resources", "vite.config.ts"]
}
```

`users/index` is now `Resources/pages/users/index.tsx`. Use kebab-case for the files and folders in `Resources`, such as `pages/users/edit-profile.tsx`, and the same names in `Inertia.Render`. Vite doesn't check types, so run `npx tsc` to do that, or `npm run typecheck` in a new app. To publish, run `npx vite build` first. Open pages reload by themselves after a new build.

In development, there are two ways to start the app:

- `dotnet watch` starts Vite with `npm run dev`, so pages update as you edit them. Vite keeps running while the app restarts, and stops within 30 seconds of the app if it doesn't come back.
- `dotnet run` builds the frontend with `npm run build`, and then starts the app with the built files. If the build fails, the app doesn't start.

This needs `ASPNETCORE_ENVIRONMENT` to be `Development`, as `launchSettings.json` does in new apps. If Vite's port is in use, it takes the next one, and the plugin in `vite.bridge.ts` tells the app. If Vite can't start, the page says why.

If you start Vite yourself before the app, both commands use that one. To change what happens, set these in `inertia.Vite`:

| Option | |
|---|---|
| `DevCommand` | The command that `dotnet watch` starts Vite with, such as `"pnpm dev"`. Set it to `null` to start Vite yourself. |
| `BuildCommand` | The command that `dotnet run` builds the frontend with, such as `"pnpm build"`. Set it to `null` to build it yourself. |
| `DevServer` | The address of a dev server that runs elsewhere, such as in a container. Include Vite's `base` if you set one, such as `"http://localhost:5173/frontend/"`. Set it to `null` to always use the built files, without building them. |
| `HotDataReload` | Set it to `false` to leave open pages alone when the app's code changes. |

With `dotnet watch`, open pages update in two ways, and keep their state, such as a half-filled form:

- **Hot Module Replacement (HMR)** is for the frontend. When you edit a file in `Resources`, Vite replaces it in the page.
- **Hot Data Reload (HDR)** is for the server. When you edit a route, or a service it uses, the page fetches its props again. If the app has to restart, this happens once it is running again.

HDR needs the plugin in `vite.bridge.ts`. If your app has an older copy, replace it with the one from a new app.

If `launchBrowser` is `true` in `launchSettings.json`, `dotnet watch` can also reload the whole page after a restart, which loses its state. New apps don't set it. To open the browser and still keep the state, set `DOTNET_WATCH_SUPPRESS_BROWSER_REFRESH` to `1` in the terminal before you run `dotnet watch`. It has no effect in `launchSettings.json`.

In tests with an in-memory server, such as `WebApplicationFactory`, Vite isn't started and nothing is built.

To write the HTML document yourself, set `Document`:

```csharp
builder.AddZtrata(options => options.UseInertia(inertia =>
{
    inertia.Document = view => $"""
        <!DOCTYPE html>
        <html lang="en">
        <head><title>My App</title>{view.Head}</head>
        <body>{view.Body}</body>
        </html>
        """;
}));
```

### Forms

[Validation](#validation) works with Inertia's forms as it is. When a form isn't valid, the browser goes back to its page, and the first message for each field is in `form.errors`, such as `form.errors.email` or `form.errors['items.0.count']`. Errors about the form as a whole are in `form.errors['']`.

The errors travel in a small encrypted cookie. If there are too many to fit, only the first are shown. If the app runs on several servers, they need to [share their data protection keys](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview).

Request bodies must be JSON, so forms that upload files don't work yet.

### Props

`Share` adds props to every page. Other props can wait until they are needed:

```csharp
builder.AddZtrata(options => options.UseInertia(inertia =>
    inertia.Share(context => new { UserName = context.User.Identity?.Name })));
```

```csharp
Inertia.Render("users/index", new
{
    Users = await users.AllAsync(),
    Stats = Inertia.Defer(() => users.CountByMonthAsync()), // Loaded once the page is showing
    Export = Inertia.Optional(() => users.ExportAsync()),   // Only if a partial reload asks for it
    Time = Inertia.Always(DateTime.UtcNow),                 // Even if a partial reload doesn't ask for it
});
```

To leave the app from a route, such as for a payment page, return `Inertia.Location("https://...")`.

## Mail

Add the `Ztrata.Mail` package to send emails, and turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseMail());
```

Each email is a class. Its constructor takes the data, and `Build` writes the email:

```csharp
using Ztrata.Mail;

public class WelcomeMail(User user) : Mailable
{
    protected override void Build(MailBuilder mail) => mail
        .To(user.Email, user.Name)
        .Subject($"Welcome, {user.Name}")
        .Text($"Hello {user.Name}!");
}
```

Send it from anywhere you can inject `IMailer`:

```csharp
await mailer.SendAsync(new WelcomeMail(user));
```

This waits for the mail server. If a request shouldn't have to, [queue the email](#queued-emails) instead.

There is also `Html`, `Cc`, `Bcc`, `ReplyTo`, and `From` to replace the default sender. `Attach("invoice.pdf", bytes)` adds a file. Call `To` and the others again to add more addresses. Values that you put in `Html` aren't escaped, so use a [component](#emails-as-components) for anything a user typed.

An email without a sender, recipient or content throws before it connects to the server. So does an address that isn't valid.

### Queued Emails

`QueueAsync` sends an email in the background, so a request doesn't wait for the mail server or fail when it is down:

```csharp
await mailer.QueueAsync(new WelcomeMail(user));
```

The email is rendered straight away, and the finished email goes into the [queue](#background-jobs). An error in the email or its component is thrown by `QueueAsync`.

If sending fails, it is tried again after 30 seconds, and the wait doubles each time. After 5 retries, the error is logged and the email isn't sent. Change the number with `Mail:Retries` in the configuration, or `mail.Retries` in `UseMail()`. An email that the server refuses for good, such as for an address that doesn't exist, isn't tried again.

Before you queue an email, keep in mind:

- **Every server that shares the queue must be able to send it.** One that runs an older version, or doesn't call `UseMail()`, marks the email as failed, and it isn't sent. Deploy this version of `Ztrata.Mail` to all of them first, and start to use `QueueAsync` in a later deployment.
- **A retry can send an email twice.** This happens if the connection drops after the server accepted the email, but before it could say so. Every attempt has the same `Message-ID`, which some mail servers and apps use to hide the second one.
- **The queue holds the whole email**, including private links such as those that reset a password. If you [store jobs](#storing-jobs-in-the-database), protect that storage as you would the emails. Drivers also keep emails that failed.
- **Large attachments may not fit in every queue.** They are stored as part of the email, and take up a third more space as JSON. Consider a link to the file instead.
- **Emails that are slow to render still hold up the request.** Send those with `SendAsync` from a [job](#background-jobs) of your own.

By default, jobs run one at a time, so a slow mail server holds up the others. Raise the queue's `Concurrency` to avoid that.

### Emails as Components

To send HTML, write the email as a Razor component. Values in it are escaped, and it can use other components. `ztrata make:mail Welcome` creates both files to start from:

```csharp
// Mail/WelcomeMail.cs
using Ztrata.Mail;

public class WelcomeMail(User user) : Mailable
{
    public User User => user;

    protected override void Build(MailBuilder mail) => mail
        .To(user.Email, user.Name)
        .Subject($"Welcome, {user.Name}")
        .View<WelcomeEmail>();
}
```

```razor
@* Emails/WelcomeEmail.razor *@
@using Ztrata.Mail
@layout MailLayout

<style>
    .button { padding: 12px 24px; background-color: #2563eb; color: #ffffff; }
</style>

<h1>Welcome, @Mail.User.Name!</h1>
<p><a class="button" href="/projects">Create a project</a></p>

@code {
    [Parameter, EditorRequired]
    public required WelcomeMail Mail { get; set; }
}
```

The component needs one `[Parameter]` of the email's type, with any name. `@inject` works as usual, and gets services from a scope of their own. Emails are also rendered in [jobs](#background-jobs), so don't rely on a request. There is no `HttpContext` or `NavigationManager`.

Links need the app's address. Set it in the configuration, and `/projects` becomes `https://example.com/projects`:

```json
{ "Mail": { "BaseUrl": "https://example.com" } }
```

If it has a path, that is kept, as in `https://example.com/app/projects`. Without a base URL, an email with a relative link or image throws instead of being sent.

CSS in `<style>` is moved to the elements it is for, as many email apps ignore stylesheets. Rules that can't be moved stay where they are, such as `@media` and `:hover`. If several rules set the same property, all values are kept in order, so an earlier one can be a fallback for apps that don't know the last. Styles on an element win from those, so add `!important` to them. Razor needs a second `@`, as in `@@media`. CSS in a `.razor.css` file isn't used.

The plain-text version is made from the HTML, with the address of each link after its text. To write it yourself, call `Text` as well.

#### Layouts

`MailLayout` is a simple layout to start from. To make your own, write a component with `@Body` in it:

```razor
@* Emails/Layouts/ShopLayout.razor *@
@inherits LayoutComponentBase
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8">
    <style>
        body { font-family: Arial, sans-serif; color: #222222; }
        .footer { font-size: 12px; color: #666666; }

        @@media (max-width: 600px) {
            .footer { font-size: 14px !important; }
        }
    </style>
</head>
<body>
    <img src="/images/logo.png" alt="My Shop" width="120">
    @Body
    <p class="footer">My Shop, 1 High Street, London</p>
</body>
</html>
```

Then use `@layout ShopLayout` in your emails, with a `@using` for its namespace. An email without `@layout` has only its own HTML.

### Mail Server

Set the default sender and the server in the app's configuration, such as `appsettings.json`:

```json
{
  "Mail": {
    "From": { "Email": "hello@example.com", "Name": "My App" },
    "Smtp": { "Host": "smtp.example.com", "Username": "my-app" }
  }
}
```

Keep the password out of your code, such as in the `Mail__Smtp__Password` environment variable. You can also change settings in code with `UseMail(mail => ...)`, which wins over the configuration.

| Setting in `Mail:Smtp` | Default | |
|---|---|---|
| `Host` | | The name of the server. Outside development, the app doesn't start without it. |
| `Port` | `587` | |
| `Security` | `Auto` | `Tls` encrypts the connection from the start, and `StartTls` before anything private is sent. `Auto` uses `Tls` on port 465, and `StartTls` on any other. If the server doesn't support it, sending fails. `None` sends everything unencrypted, including the password. |
| `Username`, `Password` | | Leave both out if the server doesn't need them. |
| `Timeout` | `00:00:30` | How long sending an email may take in total. |

If the server refuses an email, `SendAsync` throws a `MailRefusedException`. Its `IsPermanent` says whether trying again is pointless. Its message leaves out what the server said, because that often includes addresses. If you need it, it is in `Response`. If the server refuses the username and password, it throws an `AuthenticationException` from `System.Security.Authentication` with only the status.

Ztrata doesn't log addresses, subjects or content.

### Mail in Development

In development, nothing is sent. Each email is saved as a page in `.ztrata/mail`, and the log has a link that opens it in a browser. Git ignores that folder, and you can delete it at any time.

To try out a real server, or a local one such as [Mailpit](https://mailpit.axllent.org), turn on `SendInDevelopment` in `appsettings.Development.json`. Take care not to email real people:

```json
{
  "Mail": {
    "SendInDevelopment": true,
    "Smtp": { "Host": "localhost", "Port": 1025, "Security": "None" }
  }
}
```

### Other Ways to Send

To send emails in another way, such as through a provider's API, register an `IMailTransport`. It gets the finished email, and replaces SMTP. Throw a `MailRefusedException` with a status of 500 or higher if trying again is pointless, so that [queued emails](#queued-emails) aren't retried:

```csharp
builder.Services.AddSingleton<IMailTransport, MyTransport>();
```

In development, it is only used if `SendInDevelopment` is on. This also applies to tests that run the app in the Development environment, which is the default of `WebApplicationFactory`.

## Tracing

Ztrata reports what it does through .NET's own tracing, so any OpenTelemetry tool can show it, in development and in production. Add the `Ztrata.Telemetry` package, and turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseTracing(tracing => tracing.AddOtlpExporter()));
```

This traces requests, jobs and Inertia pages, and sends them to `localhost:4317`, or to the address in the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable. To see them, run the Aspire dashboard, then open `http://localhost:18888` and use the app:

```sh
docker run --rm -p 18888:18888 -p 4317:18889 -e ASPIRE_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS=true mcr.microsoft.com/aspire/dashboard:latest
```

For anything else, such as another exporter or sampling, `tracing.Configure(...)` gives you OpenTelemetry's own builder.

If the app already has an exporter, as with Aspire's `ServiceDefaults`, call `options.UseTracing()` without adding another. If you set up OpenTelemetry yourself, you don't need the package: add `AddAspNetCoreInstrumentation()` and `AddSource("Ztrata*")` to your own tracing.

| Source | Span | What it is |
|---|---|---|
| `Microsoft.AspNetCore` | The request | ASP.NET Core's own span, to which Ztrata adds the route's file and fields that weren't valid. |
| `Ztrata` | `dispatch <job>` | A job is put in the queue. |
| `Ztrata` | `run <job>` | One attempt at a job. It has a trace of its own, with a link to the `dispatch` span, even on another server. |
| `Ztrata.Inertia` | `render <component>` | A page is rendered, including the props it loads. |

| Attribute | On | Value |
|---|---|---|
| `code.file.path` | The request | The file that handled it, such as `Routes/Users/Index.cs`. |
| `ztrata.validation.failed_fields` | The request | The fields that weren't valid, such as `items[].count`. Only there if the request was refused for them. An empty name stands for the body as a whole. |
| `messaging.system.name` | Jobs | Always `ztrata`. |
| `messaging.operation.name` | Jobs | `dispatch` or `run`. |
| `messaging.operation.type` | Jobs | `send` or `process`. |
| `messaging.message.id` | Jobs | The job's ID, which stays the same when it is retried. |
| `ztrata.job.name` | Jobs | The full name of its class, or its `[JobName]`. |
| `ztrata.job.attempt` | `run` | Starts at 1. |
| `ztrata.job.result` | `run` | `succeeded`, `retrying`, `failed`, `interrupted` if the app shut down, `lost` if its reservation ran out, or `unsaved` if the queue could not save the result. A job that is `lost` or `unsaved` may run again. |
| `ztrata.inertia.component` | `render` | The component's name. |
| `ztrata.inertia.partial` | `render` | Whether it was a partial reload. |
| `ztrata.inertia.props.size` | `render` | The size of the props as JSON, in bytes. |
| `error.type` | Jobs, `render` | The type of the exception, if there was one. |

Ztrata never includes a job's properties, the values of fields or props, the keys of dictionaries, or the messages of exceptions, as those can hold personal data.

## Command Line

Create an app, then add to it from anywhere inside its folder:

```sh
ztrata new MyApp
cd MyApp

ztrata make:route "Users/[Id]" --methods get,delete  # Routes/Users/[Id].cs
ztrata make:service UserRepository                   # Services/UserRepository.cs
ztrata make:job SendWelcomeEmail                     # Jobs/SendWelcomeEmail.cs
ztrata make:mail Welcome                             # Mail/WelcomeMail.cs and Emails/WelcomeEmail.razor
ztrata make:factory User                             # Factories/UserFactory.cs
ztrata make:migration AddPosts                       # Migrations/<date>_AddPosts.cs
ztrata db:seed                                       # Runs your seeders
ztrata migrate                                       # Applies pending migrations
ztrata migrate:status                                # Lists applied and pending migrations
ztrata migrate:rollback                              # Undoes the latest migration, which can delete data
ztrata migrate:fresh                                 # Drops the database, then migrates
```

There are two kinds of app:

| Command | App |
|---|---|
| `ztrata new MyApp` | **Empty:** a single route, and nothing but `AddZtrata` and `UseZtrata`. |
| `ztrata new MyApp --inertia` | **Pages:** [Inertia pages](#inertia-pages) in React and TypeScript, built with Vite. Add `vue` or `svelte` for another framework. Needs [Node.js](https://nodejs.org) 22.12 or later. |
| `ztrata new MyApp --inertia --auth` | **Account pages:** React pages for registration, sign-in, password reset, email confirmation, account settings, passkeys, and two-factor authentication. |

They are also available as `dotnet new empty` and `dotnet new pages`, once you run `dotnet new install Ztrata.Templates`.

#### Start an app with account pages

```sh
ztrata new MyApp --inertia --auth
cd MyApp
npm install
dotnet watch
```

Open `http://localhost:5080`. In development, the app applies the included SQLite migrations on startup. Confirmation and password reset emails appear as HTML files in `.ztrata/mail/`. If you change the development URL, update `Mail:BaseUrl` in `appsettings.Development.json` so email links open the right address.

The routes in `Routes/` and pages in `Resources/pages/auth/` and `Resources/pages/settings/` are yours to edit. `Ztrata.Authentication` handles passwords, cookies, account-link tokens, passkeys, and two-factor authentication. The starter defaults to React. Use `ztrata new MyApp --inertia vue --auth` for Vue or `ztrata new MyApp --inertia svelte --auth` for Svelte.

For deployment, configure `Mail:BaseUrl`, `Mail:From`, and [SMTP](#mail), then [apply the migrations](#deploying) before starting the app.

To add the same flow to an existing Inertia app:

1. Add `Ztrata.Authentication` and `Ztrata.Data.Migrations`. Add a model that inherits from `Authenticatable<User>` to your existing `DbContext`, or follow the [database setup](#database-models) to add a context.
2. Add `.UseAuthentication<User>()` and `.UseMail()` to your `AddZtrata` options. Configure mail as above and set the development base URL to match your app.
3. Copy the account routes and frontend from a starter generated for your framework, including its shared Inertia props. Update the C# namespaces and model references to match your app, add the starter's passkey and two-factor entities to your context, and add navigation to `/register`, `/login`, and `/settings/general`.
4. Create a migration for your context with `ztrata make:migration AddAccounts`, then apply it with `ztrata migrate`. See [Authentication](#authentication) for the underlying APIs.

Routes handle `GET` unless you pass `--methods`. Parameters named `Id`, or ending in `Id`, start out as an `int`, and others as a `string`. Keep the quotes around paths with `[ ]`, since some shells treat brackets as a pattern.

Services are scoped unless you pass `--singleton` or `--transient`. Existing files are left alone unless you pass `--force`. `make:mail` needs the [`Ztrata.Mail`](#mail) package. `make:factory` and `db:seed` need the [`Ztrata.Data.Seeding`](#factories-and-seeders) package, and the `migrate` commands need [`Ztrata.Data.Migrations`](#migrations). `make:migration` needs [`dotnet ef`](#migrations).

**Ztrata** removes the ceremony from building modern .NET web applications—letting you focus on shipping features while keeping compile-time safety and blazing performance.
