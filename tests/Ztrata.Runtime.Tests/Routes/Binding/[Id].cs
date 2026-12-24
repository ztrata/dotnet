using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Ztrata.Runtime.Tests.Routes.Binding;

public abstract record Animal(string Name);

public record Dog(string Name, bool Barks) : Animal(Name);

public static class ById
{
    public static async Task<Results<Ok<int>, NotFound>> Get(int id)
    {
        await Task.Yield();
        return id == 0 ? TypedResults.NotFound() : TypedResults.Ok(id);
    }

    public static Animal Delete(int id) => new Dog("Rex " + id, true);
}
