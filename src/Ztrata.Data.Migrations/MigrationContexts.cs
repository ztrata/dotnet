using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Data.Migrations;

/// <summary>Finds the app's contexts, whether they were added with <c>UseData</c> or <c>AddDbContext</c>.</summary>
internal static class MigrationContexts
{
    /// <summary>Finds the context to use, which only has to be named if several have migrations.</summary>
    public static DbContext Choose(IServiceProvider scope, string? name)
    {
        var all = FindAll(scope);
        if (all.Length == 0)
        {
            throw new MigrationException("The app has no DbContext. Add one with UseData in Program.cs.");
        }

        if (name is not null)
        {
            return all.Where(db => db.GetType().Name == name || db.GetType().FullName == name).ToArray() switch
            {
                [] => throw new MigrationException($"There is no DbContext called '{name}'. Choose from: {List(all)}."),
                [var db] when HasMigrations(db) => db,
                [_] => throw NoMigrations($"'{name}' has no migrations."),
                var several => throw new MigrationException(
                    $"There is more than one DbContext called '{name}'. Choose from: {string.Join(", ", several.Select(static db => db.GetType().FullName))}."),
            };
        }

        return all.Where(HasMigrations).ToArray() switch
        {
            [] => throw NoMigrations("The app has no migrations."),
            [var db] => db,
            var several => throw new MigrationException(
                $"The app has more than one DbContext with migrations. Choose one with --context: {List(several)}."),
        };
    }

    public static DbContext[] FindWithMigrations(IServiceProvider scope) => [.. FindAll(scope).Where(HasMigrations)];

    // AddDbContext registers these for each context, which is also how 'dotnet ef' finds them.
    private static DbContext[] FindAll(IServiceProvider scope) => [.. scope.GetServices<DbContextOptions>()
        .Select(static options => options.ContextType)
        .Distinct()
        .OrderBy(static type => type.FullName, StringComparer.Ordinal)
        .Select(type => (DbContext)ActivatorUtilities.GetServiceOrCreateInstance(scope, type))];

    private static bool HasMigrations(DbContext db) => db.Database.IsRelational() && db.Database.GetMigrations().Any();

    private static MigrationException NoMigrations(string problem) =>
        new($"{problem} Create the first one with 'dotnet ef migrations add Initial'.");

    private static string List(IEnumerable<DbContext> contexts) =>
        string.Join(", ", contexts.Select(static db => db.GetType().Name));
}
