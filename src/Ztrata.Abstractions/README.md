# Ztrata.Abstractions

The attributes and interfaces that [Ztrata](https://www.nuget.org/packages/Ztrata) looks for in your code. It targets .NET Standard 2.0 and doesn't depend on ASP.NET Core.

The `Ztrata` package already includes it, so apps don't need to install it. Add it to a class library that only needs these types:

```sh
dotnet add package Ztrata.Abstractions --prerelease
```

## What's inside

| Namespace | Types |
|---|---|
| `Ztrata.DependencyInjection` | `[Scoped]`, `[Singleton]` and `[Transient]`, which register a class as a service |
| `Ztrata.Queues` | `IShouldQueue`, `IQueue`, `[Retry]` and `[JobName]`, for background jobs |
| `Ztrata.Validation` | `IShouldValidate` and `ValidationErrors`, for validation rules that need a service |

This package has no behavior of its own. The source generator in `Ztrata` does the work.

See the [full documentation](https://github.com/ztrata/dotnet#readme).
