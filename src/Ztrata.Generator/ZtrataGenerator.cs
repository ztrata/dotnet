using Microsoft.CodeAnalysis;
using Ztrata.Generator.Emitters;
using Ztrata.Generator.Models;
using Ztrata.Generator.Pipelines;

namespace Ztrata.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class ZtrataGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var serviceResults = ServicePipeline.Create(context);
        var jobResults = QueuePipeline.Create(context);
        var routeResults = RoutePipeline.Create(context);

        var diagnostics = serviceResults.Combine(jobResults).Combine(routeResults).Select(static (results, _) =>
        {
            var ((services, jobs), routes) = results;
            return new EquatableArray<DiagnosticModel>(
            [
                .. services.Select(static result => result.Diagnostic).OfType<DiagnosticModel>(),
                .. jobs.SelectMany(static result => result.Diagnostics),
                .. routes.Diagnostics,
            ]);
        });
        context.RegisterSourceOutput(diagnostics, static (output, diagnostics) =>
        {
            foreach (var diagnostic in diagnostics)
            {
                output.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        });

        // Locations are left out from here on, so moving code around doesn't regenerate anything.
        var services = serviceResults.Select(static (results, _) => new EquatableArray<ServiceModel>(
            [.. results.Select(static result => result.Service).OfType<ServiceModel>()]));
        var jobs = jobResults.Select(static (results, _) => new EquatableArray<JobModel>(
            [.. results.Select(static result => result.Job).OfType<JobModel>()]));
        var routes = routeResults.Select(static (results, _) => new EquatableArray<RouteModel>(
            [.. results.Routes.Select(static located => located.Route)]));

        // Generated code needs ASP.NET Core and the Ztrata package. RouteBinding is only there when both are.
        var canBootstrap = context.CompilationProvider.Select(static (compilation, _) =>
            compilation.GetTypeByMetadataName("Ztrata.Routing.RouteBinding") is not null);

        context.RegisterSourceOutput(services.Combine(jobs).Combine(routes).Combine(canBootstrap), static (output, input) =>
        {
            var (((services, jobs), routes), canBootstrap) = input;
            if (canBootstrap)
            {
                output.AddSource(ZtrataBootstrapperEmitter.FileName, ZtrataBootstrapperEmitter.Emit(services, jobs, routes.Any()));
            }
        });

        context.RegisterSourceOutput(routes.Combine(canBootstrap), static (output, input) =>
        {
            var (routes, canBootstrap) = input;
            if (canBootstrap && routes.Any())
            {
                output.AddSource(RouteEmitter.FileName, RouteEmitter.Emit([.. routes]));
                if (ValidatorEmitter.Emit(routes) is { } validators)
                {
                    output.AddSource(ValidatorEmitter.FileName, validators);
                }
            }
        });
    }
}
