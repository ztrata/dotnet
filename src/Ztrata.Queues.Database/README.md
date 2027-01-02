# Ztrata.Queues.Database

Keeps the background jobs of [Ztrata](https://www.nuget.org/packages/Ztrata) in your app's own database, so they survive a crash and can be shared between servers. It works with SQLite, PostgreSQL and SQL Server.

## Install

```sh
dotnet add package Ztrata.Queues.Database --prerelease
```

## Set up

Choose the context that holds the jobs in `Program.cs`. Register it with `UseData`, from [`Ztrata.Data`](https://www.nuget.org/packages/Ztrata.Data):

```csharp
using Ztrata.Queues;

builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .UseQueue()
    .WithDatabase<AppDb>());
```

This adds two tables to the context, `QueuedJobs` and `FailedJobs`. Create them with a migration:

```sh
ztrata make:migration AddQueue
ztrata migrate
```

Jobs are dispatched as before, with `DispatchAsync`. They can run more than once, such as when a server stops halfway, so write them to be safe to repeat.

## Transactions

`DispatchAsync` stores a job straight away, whatever happens to your other changes. To save both or neither, add the job to the context instead:

```csharp
db.Orders.Add(order);
db.AddJob(new NotifyWarehouse(order.Number));
await db.SaveChangesAsync();
```

If the job needs a key that the database generates, save twice in a transaction. The job only runs once that is committed, and never if it is rolled back:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync();
db.Orders.Add(order);
await db.SaveChangesAsync();

db.AddJob(new SendReceipt(order.Id), delay: TimeSpan.FromMinutes(5));
await db.SaveChangesAsync();
await transaction.CommitAsync();
```

## Separate workers

Servers that use the same database share the queue. To only dispatch jobs on some of them, turn off their workers:

```csharp
.UseQueue(queue => queue.RunJobs = false)
```

Jobs start straight away on the server that dispatched them. Other servers check for them every 5 seconds, which you can change:

```csharp
.WithDatabase<AppDb>(queue => queue.PollInterval = TimeSpan.FromSeconds(1))
```

If a server stops, another one runs its jobs once their reservation is over, which is a minute by default. Servers use their own clocks for this, so keep those in sync.

## Failed jobs

Jobs that failed for good move to `FailedJobs`, with their data, exception, number of attempts and time. Read them with `db.Set<FailedJob>()`.

**They can hold private data**, such as the links in a password reset email, and so can the messages of exceptions. Protect the table as you would the rest of your data. Failed jobs are kept forever unless you set a limit:

```csharp
.WithDatabase<AppDb>(queue => queue.KeepFailedJobsFor = TimeSpan.FromDays(30))
```

## Good to know

- Turn on `READ_COMMITTED_SNAPSHOT` in SQL Server, unless EF Core created the database, which does so itself. Without it, the queue waits for any open transaction that has added a job.
- EF Core logs every check at the `Information` level. To hide them, set `Microsoft.EntityFrameworkCore.Database.Command` to `Warning` under `Logging:LogLevel`.
- To rename the tables, use `modelBuilder.Entity<QueuedJob>().ToTable("...")` in `OnModelCreating`.

See the [full documentation](https://github.com/ztrata/dotnet#storing-jobs-in-the-database).
