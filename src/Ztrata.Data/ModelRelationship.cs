using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ztrata.Data;

/// <summary>Checks whether one model belongs to another, using the one relationship there is between their types.</summary>
internal static class ModelRelationship
{
    /// <summary>Gets the check to use. Throws if it isn't clear what "belongs to" means for these types.</summary>
    public static Func<TParent, TModel, CancellationToken, Task<bool>> Find<TParent, TModel>(DbContext db)
        where TParent : Model
        where TModel : Model
    {
        var checks = new List<Func<TParent, TModel, CancellationToken, Task<bool>>>();
        var model = db.Model.FindEntityType(typeof(TModel))!;
        if (db.Model.FindEntityType(typeof(TParent)) is { } parent)
        {
            var toParent = GetForeignKeys(model, parent).ToArray();
            foreach (var foreignKey in toParent)
            {
                checks.Add((parent, model, _) => Task.FromResult(Matches(foreignKey, db.Entry(model), db.Entry(parent))));
            }

            // The other way round, as in a post and its author. A type related to itself was already covered above.
            foreach (var foreignKey in GetForeignKeys(parent, model).Except(toParent))
            {
                checks.Add((parent, model, _) => Task.FromResult(Matches(foreignKey, db.Entry(parent), db.Entry(model))));
            }

            // Many-to-many, which can be declared on either side or on both.
            var toModel = parent.GetSkipNavigations().Where(navigation => navigation.TargetEntityType.IsAssignableFrom(model)).ToArray();
            foreach (var navigation in toModel)
            {
                checks.Add((parent, model, token) => ContainsAsync(db, parent, navigation, model, token));
            }

            foreach (var navigation in model.GetSkipNavigations()
                .Where(navigation => navigation.TargetEntityType.IsAssignableFrom(parent))
                .Where(navigation => !toModel.Contains(navigation) && !toModel.Contains(navigation.Inverse)))
            {
                checks.Add((parent, model, token) => ContainsAsync(db, model, navigation, parent, token));
            }
        }

        return checks.Count == 1
            ? checks[0]
            : throw new InvalidOperationException(
                $"Cannot check that a '{typeof(TModel)}' belongs to the '{typeof(TParent)}' before it in the route, because " +
                $"{(checks.Count == 0 ? "they are not related" : "they are related in more than one way")}. " +
                "Mark the parameter with [Unscoped] to load it by its key alone, and check in the handler that it may be used.");
    }

    private static IEnumerable<IForeignKey> GetForeignKeys(IEntityType dependent, IEntityType principal) =>
        dependent.GetForeignKeys().Where(foreignKey => foreignKey.PrincipalEntityType.IsAssignableFrom(principal));

    private static bool Matches(IForeignKey foreignKey, EntityEntry dependent, EntityEntry principal) =>
        foreignKey.Properties.Select(property => dependent.Property(property.Name).CurrentValue)
            .SequenceEqual(foreignKey.PrincipalKey.Properties.Select(property => principal.Property(property.Name).CurrentValue));

    private static Task<bool> ContainsAsync<TItem>(
        DbContext db,
        Model owner,
        ISkipNavigation navigation,
        TItem item,
        CancellationToken cancellationToken)
        where TItem : Model =>
        db.Entry(owner).Collection(navigation.Name).Query().Cast<TItem>().AnyAsync(other => other == item, cancellationToken);
}
