using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ztrata.Data;

/// <summary>Leaves soft-deleted models out of queries.</summary>
internal static class SoftDeleteFilter
{
    public static bool IsNeeded(Type type) => typeof(ISoftDeletes).IsAssignableFrom(type);

    public static void Add(IConventionEntityType entity)
    {
        // Derived types share the filter of the type they are stored with.
        if (IsNeeded(entity.ClrType) && (entity.BaseType is null || !IsNeeded(entity.BaseType.ClrType)))
        {
            var model = Expression.Parameter(entity.ClrType, "model");
            var deletedAt = Expression.Property(model, nameof(ISoftDeletes.DeletedAt));
            entity.SetQueryFilter(
                SoftDeletes.FilterName,
                Expression.Lambda(Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTime?))), model));
        }
    }
}
