using Ztrata.Kitchen.Services;

namespace Ztrata.Kitchen.Routes.Users;

public static class UserById
{
    public static IResult Get(int id, IUserRepository users) =>
        users.Find(id) is { } user ? TypedResults.Ok(user) : TypedResults.NotFound();

    public static IResult Delete(int id, IUserRepository users) =>
        users.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound();
}
