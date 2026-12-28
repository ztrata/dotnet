using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ztrata.Data;

/// <summary>Adds the soft delete filter, and marks the dates Ztrata sets as UTC when they are read.</summary>
internal sealed class ModelConvention : IModelFinalizingConvention, IConventionSetPlugin
{
    // Most databases don't store the kind of a date, and without it JSON would leave out the "Z".
    private static readonly ValueConverter<DateTime, DateTime> Utc = new(
        static date => date,
        static date => DateTime.SpecifyKind(date, DateTimeKind.Utc));

    public ConventionSet ModifyConventions(ConventionSet conventionSet)
    {
        // First, so that EF Core's own conventions still process what is added here.
        conventionSet.ModelFinalizingConventions.Insert(0, this);
        return conventionSet;
    }

    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entity in modelBuilder.Metadata.GetEntityTypes())
        {
            if (!typeof(Model).IsAssignableFrom(entity.ClrType))
            {
                continue;
            }

            foreach (var property in entity.GetDeclaredProperties())
            {
                if (property.Name is nameof(Model.CreatedAt) or nameof(Model.UpdatedAt)
                    || (property.Name == nameof(ISoftDeletes.DeletedAt) && SoftDeleteFilter.IsNeeded(entity.ClrType)))
                {
                    property.Builder.HasConversion(Utc);
                }
            }

            SoftDeleteFilter.Add(entity);
        }
    }
}
