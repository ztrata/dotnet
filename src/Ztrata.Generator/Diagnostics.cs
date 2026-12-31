using Microsoft.CodeAnalysis;

namespace Ztrata.Generator;

internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor ServiceCannotBeRegistered = new(
        "ZTR001",
        "Service cannot be registered",
        "'{0}' cannot be registered as a service because it is {1}",
        "Ztrata.DependencyInjection",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MultipleLifetimes = new(
        "ZTR002",
        "Service has more than one lifetime",
        "'{0}' has more than one lifetime attribute; keep only one of [Singleton], [Scoped] or [Transient]",
        "Ztrata.DependencyInjection",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidServiceBaseType = new(
        "ZTR003",
        "Service base type cannot be registered",
        "BaseType on '{0}' must name a base class accessible to generated code, with all generic arguments specified",
        "Ztrata.DependencyInjection",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NoRouteClass = new(
        "ZTR101",
        "Route file has no route class",
        "'{0}' needs a static class with a public static Get, Post, Put, Patch or Delete method, or with [HealthChecks]; move other code out of the Routes folder",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MultipleRouteClasses = new(
        "ZTR102",
        "Route file has more than one route class",
        "'{0}' has more than one route class; a file maps to a single URL, so move '{1}' to its own file",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidRoutePath = new(
        "ZTR103",
        "Route file path is not a valid URL",
        "'{0}' cannot be turned into a URL because {1}",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MissingRouteParameter = new(
        "ZTR104",
        "Handler is missing a route parameter",
        "'{0}' needs a parameter named '{1}' to match [{2}] in the file path",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ParameterCannotBeBound = new(
        "ZTR105",
        "Handler parameter cannot be bound",
        "Parameter '{0}' cannot be bound because {1}",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidHandler = new(
        "ZTR106",
        "Method cannot handle requests",
        "'{0}' cannot handle requests because {1}",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DuplicateRoute = new(
        "ZTR107",
        "Route is already handled",
        "{0} {1} is already handled by '{2}'",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidHealthRoute = new(
        "ZTR108",
        "[HealthChecks] is not valid",
        "'{0}' cannot be a health route because {1}",
        "Ztrata.Routing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidHealthCheck = new(
        "ZTR401",
        "Health check cannot be registered",
        "'{0}' cannot be registered as a health check because {1}",
        "Ztrata.Health",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor JobCannotBeQueued = new(
        "ZTR201",
        "Job cannot be queued",
        "'{0}' cannot be queued because {1}",
        "Ztrata.Queues",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidJobMethod = new(
        "ZTR202",
        "Job method is missing or cannot be used",
        "'{0}' cannot be run because {1}",
        "Ztrata.Queues",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor JobParameterCannotBeResolved = new(
        "ZTR203",
        "Job method parameter cannot be resolved",
        "Parameter '{0}' cannot be resolved because {1}",
        "Ztrata.Queues",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidRetry = new(
        "ZTR204",
        "[Retry] is not valid",
        "[Retry] on '{0}' is not valid because {1}",
        "Ztrata.Queues",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SeederCannotBeRun = new(
        "ZTR301",
        "Seeder cannot be run",
        "'{0}' cannot be run as a seeder because {1}",
        "Ztrata.Data",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidSeederMethod = new(
        "ZTR302",
        "Seeder method is missing or cannot be used",
        "'{0}' cannot be run because {1}",
        "Ztrata.Data",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor SeederParameterCannotBeResolved = new(
        "ZTR303",
        "Seeder method parameter cannot be resolved",
        "Parameter '{0}' cannot be resolved because {1}",
        "Ztrata.Data",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
