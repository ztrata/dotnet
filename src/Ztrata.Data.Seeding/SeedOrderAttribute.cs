namespace Ztrata.Data.Seeding;

/// <summary>
/// Decides when a seeder runs. Lower numbers go first, and seeders without this attribute count as 0.
/// Seeders with the same number run in order of their names.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class SeedOrderAttribute(int order) : Attribute
{
    public int Order { get; } = order;
}
