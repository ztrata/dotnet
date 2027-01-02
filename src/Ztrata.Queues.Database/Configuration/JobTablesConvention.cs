using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ztrata.Queues;

/// <summary>Adds the tables before <c>OnModelCreating</c> runs, so that an app can still change them there, such as their names.</summary>
internal sealed class JobTablesConvention : IModelInitializedConvention, IModelFinalizingConvention, IConventionSetPlugin
{
    // Most databases don't store the kind of a date.
    private static readonly ValueConverter<DateTime, DateTime> Utc = new(
        static date => date,
        static date => DateTime.SpecifyKind(date, DateTimeKind.Utc));

    public ConventionSet ModifyConventions(ConventionSet conventionSet)
    {
        conventionSet.ModelInitializedConventions.Add(this);
        conventionSet.ModelFinalizingConventions.Insert(0, this);
        return conventionSet;
    }

    public void ProcessModelInitialized(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        Add(modelBuilder, typeof(QueuedJob), nameof(QueuedJob.AvailableAt));
        Add(modelBuilder, typeof(FailedJob), nameof(FailedJob.FailedAt));
    }

    /// <summary>
    /// EF Core uses the same conventions for the table that remembers which migrations were applied. If these tables were in there too,
    /// it would create them before the migration does, which then fails.
    /// </summary>
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        if (modelBuilder.Metadata.FindEntityType(typeof(HistoryRow)) is null)
        {
            return;
        }

        foreach (var type in new[] { typeof(QueuedJob), typeof(FailedJob) })
        {
            if (modelBuilder.Metadata.FindEntityType(type) is { } entity)
            {
                modelBuilder.HasNoEntityType(entity, fromDataAnnotation: true);
            }
        }
    }

    // As if they had attributes, because EF Core removes types that it only found by convention and that nothing refers to.
    private static void Add(IConventionModelBuilder modelBuilder, Type type, string date) =>
        modelBuilder.Entity(type, fromDataAnnotation: true)?
            .Property(typeof(DateTime), date, fromDataAnnotation: true)?
            .HasConversion(Utc, fromDataAnnotation: true);
}
