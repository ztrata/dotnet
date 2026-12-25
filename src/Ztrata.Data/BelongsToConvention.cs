using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;

namespace Ztrata.Data;

/// <summary>Adds a foreign key for each <see cref="BelongsToAttribute{TModel}"/>, unless the context already has one.</summary>
internal sealed class BelongsToConvention : IModelFinalizingConvention, IConventionSetPlugin
{
    public ConventionSet ModifyConventions(ConventionSet conventionSet)
    {
        // After this one, as it removes relationships without navigation properties that aren't from OnModelCreating.
        var conventions = conventionSet.ModelFinalizingConventions;
        var cleanup = conventions.FindIndex(static convention => convention is ModelCleanupConvention);
        conventions.Insert(cleanup + 1, this);
        return conventionSet;
    }

    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        // Copied, as adding a relationship can change the model.
        var keys = modelBuilder.Metadata.GetEntityTypes()
            .SelectMany(static entity => entity.GetDeclaredProperties())
            .Select(static property => (Property: property, Model: GetModel(property)))
            .Where(static key => key.Model is not null)
            .ToArray();

        foreach (var (property, model) in keys)
        {
            var entity = (IConventionEntityType)property.DeclaringType;
            var name = $"{entity.ClrType.Name}.{property.Name}";
            var principal = modelBuilder.Metadata.FindEntityType(model!)
                ?? throw new InvalidOperationException(
                    $"'{name}' belongs to '{model}', which is not in the DbContext. Add a DbSet<{model!.Name}> to it.");

            if (entity.FindForeignKeys(property).Any(foreignKey => foreignKey.PrincipalEntityType == principal))
            {
                continue;
            }

            var relationship = FindNavigation(entity, principal, keys.Count(key => key.Property.DeclaringType == entity && key.Model == model)) is { } found
                ? found.Builder.HasForeignKey([property], fromDataAnnotation: true)
                : entity.Builder.HasRelationship(principal, [property], fromDataAnnotation: true);

            if (relationship is null)
            {
                throw new InvalidOperationException(
                    $"'{name}' could not be related to '{model}'. Remove the attribute, and configure the relationship in OnModelCreating.");
            }
        }
    }

    /// <summary>
    /// Finds the relationship that EF Core made for a navigation property, such as <c>User.Posts</c>, with a column of its own
    /// because it didn't recognise the name of the key. With several keys to choose from, it is left alone.
    /// </summary>
    private static IConventionForeignKey? FindNavigation(IConventionEntityType entity, IConventionEntityType principal, int keys)
    {
        var candidates = entity.GetDeclaredForeignKeys()
            .Where(foreignKey => foreignKey.PrincipalEntityType == principal
                && (foreignKey.GetPropertiesConfigurationSource() is null or ConfigurationSource.Convention)
                && foreignKey.Properties.All(static property => property.IsShadowProperty()))
            .ToArray();
        return keys == 1 && candidates.Length == 1 ? candidates[0] : null;
    }

    private static Type? GetModel(IConventionProperty property) =>
        property.PropertyInfo?.GetCustomAttributes(inherit: true).OfType<IBelongsTo>().SingleOrDefault()?.Model;
}
