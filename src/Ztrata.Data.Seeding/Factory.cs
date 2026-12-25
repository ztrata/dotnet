using Bogus;
using Microsoft.EntityFrameworkCore;

namespace Ztrata.Data.Seeding;

/// <summary>
/// Creates models filled with fake data. Methods that change a factory return a copy, so one factory can be reused.
/// </summary>
/// <typeparam name="T">The model, as in <c>class UserFactory : Factory&lt;User&gt;</c>.</typeparam>
public abstract class Factory<T>
    where T : class
{
    private Action<T, Faker>[] _changes = [];
    private Faker _faker = new();

    /// <summary>Creates one model. Called again for each model that is made.</summary>
    /// <param name="fake">Makes up names, addresses, dates and so on.</param>
    protected abstract T Define(Faker fake);

    /// <summary>Changes each model after it has been defined, in the order the changes were added.</summary>
    public Factory<T> With(Action<T> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return With((model, _) => change(model));
    }

    /// <inheritdoc cref="With(Action{T})"/>
    public Factory<T> With(Action<T, Faker> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var copy = Copy();
        copy._changes = [.. _changes, change];
        return copy;
    }

    /// <summary>Makes the same fake data every time the program runs.</summary>
    public Factory<T> WithSeed(int seed)
    {
        var copy = Copy();
        copy._faker = new Faker { Random = new Randomizer(seed) };
        return copy;
    }

    /// <summary>Makes a model without saving it.</summary>
    public T Make()
    {
        var model = Define(_faker);
        foreach (var change in _changes)
        {
            change(model, _faker);
        }

        return model;
    }

    /// <summary>Makes several models without saving them.</summary>
    public List<T> MakeMany(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var models = new List<T>(count);
        for (var i = 0; i < count; i++)
        {
            models.Add(Make());
        }

        return models;
    }

    /// <summary>Makes a model and inserts it. This saves every change in the context.</summary>
    public async Task<T> CreateAsync(DbContext db, CancellationToken cancellationToken = default) =>
        (await CreateManyAsync(db, 1, cancellationToken))[0];

    /// <summary>Makes several models and inserts them together. This saves every change in the context.</summary>
    public async Task<List<T>> CreateManyAsync(DbContext db, int count, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        var models = MakeMany(count);
        db.AddRange(models);
        await db.SaveChangesAsync(cancellationToken);
        return models;
    }

    private Factory<T> Copy() => (Factory<T>)MemberwiseClone();
}
