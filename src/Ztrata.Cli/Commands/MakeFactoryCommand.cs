using System.CommandLine;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

internal sealed class MakeFactoryCommand : MakeCommand
{
    private const string Suffix = "Factory";

    private readonly string _directory;

    public MakeFactoryCommand(string directory)
        : base("make:factory", "Add a factory that makes models with fake data", "name", "The model or class name, such as User or UserFactory", directory) =>
        _directory = directory;

    protected override IReadOnlyList<SourceFile> CreateFiles(string name, ParseResult result)
    {
        if (name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^3];
        }

        if (!name.EndsWith(Suffix, StringComparison.Ordinal))
        {
            name += Suffix;
        }

        return [ClassFile.Create("Factories", name, (@namespace, className) =>
        {
            var model = className[..^Suffix.Length];
            if (model.Length == 0)
            {
                throw new CliException("Give the name of a model, such as User.");
            }

            // Not needed for a namespace that the factory is inside of.
            var modelNamespace = Project.Find(_directory).FindNamespace(model);
            var import = modelNamespace is null || $"{@namespace}.".StartsWith($"{modelNamespace}.", StringComparison.Ordinal)
                ? ""
                : $"using {modelNamespace};\n";

            return $$"""
                using Bogus;
                {{import}}using Ztrata.Data.Seeding;

                namespace {{@namespace}};

                public class {{className}} : Factory<{{model}}>
                {
                    protected override {{model}} Define(Faker fake) => new()
                    {
                        // Name = fake.Name.FullName(),
                    };
                }
                """;
        })];
    }
}
