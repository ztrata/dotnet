using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ztrata.Data.Migrations;

/// <summary>Finds the app's contexts, whether they were added with <c>UseData</c> or <c>AddDbContext</c>.</summary>
/// <param name="registrations">
/// The app's services. Only their types are read, since asking the app for its contexts would configure all of them,
/// and one that isn't used may need settings that aren't there.
/// </param>
internal sealed class MigrationContexts(IServiceCollection registrations)
{
    /// <summary>Finds the context to use, which only has to be named if several have migrations.</summary>
    public DbContext Choose(IServiceProvider scope, string? name)
    {
        var types = FindTypes();
        if (types.Length == 0)
        {
            throw new MigrationException("The app has no DbContext. Add one with UseData in Program.cs.");
        }

        if (name is not null)
        {
            var type = types.Where(type => type.Name == name || type.FullName == name).ToArray() switch
            {
                [] => throw new MigrationException($"There is no DbContext called '{name}'. Choose from: {List(types)}."),
                [var match] => match,
                var several => throw new MigrationException(
                    $"There is more than one DbContext called '{name}'. Choose from: {string.Join(", ", several.Select(static type => type.FullName))}."),
            };
            var db = Create(scope, type);
            return HasMigrations(db) ? db : throw NoMigrations($"'{name}' has no migrations.");
        }

        return FindWithMigrations(scope) switch
        {
            [] => throw NoMigrations("The app has no migrations."),
            [var db] => db,
            var several => throw new MigrationException(
                $"The app has more than one DbContext with migrations. Choose one with --context: {List(several.Select(static db => db.GetType()))}."),
        };
    }

    public DbContext[] FindWithMigrations(IServiceProvider scope) =>
        [.. FindTypes().Select(type => Create(scope, type)).Where(HasMigrations)];

    // Every way to add a context also adds its options, as DbContextOptions<TContext>.
    private Type[] FindTypes() => [.. registrations
        .Select(static registration => registration.ServiceType)
        .Where(static type => type.IsConstructedGenericType && type.GetGenericTypeDefinition() == typeof(DbContextOptions<>))
        .Select(static type => type.GenericTypeArguments[0])
        .Distinct()
        .OrderBy(static type => type.FullName, StringComparer.Ordinal)];

    private static DbContext Create(IServiceProvider scope, Type type) =>
        (DbContext)ActivatorUtilities.GetServiceOrCreateInstance(scope, type);

    private static bool HasMigrations(DbContext db) => db.Database.IsRelational() && db.Database.GetMigrations().Any();

    private static MigrationException NoMigrations(string problem) =>
        new($"{problem} Create the first one with 'dotnet ef migrations add Initial'.");

    private static string List(IEnumerable<Type> types) => string.Join(", ", types.Select(static type => type.Name));
}
