using Microsoft.CodeAnalysis;
using Ztrata.Generator.Pipelines;

namespace Ztrata.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class ZtrataGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        RoutePipeline.Register(context);
        ServicePipeline.Register(context);
        QueuePipeline.Register(context);
    }
}
