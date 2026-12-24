using Ztrata.Kitchen.Services;

namespace Ztrata.Kitchen.Routes.Users;

public record CreateUser(string Name);

public static class UsersIndex
{
    public static IReadOnlyList<User> Get(string? search, IUserRepository users) => users.All(search);

    public static IResult Post(CreateUser body, IUserRepository users)
    {
        var user = users.Add(body.Name);
        return TypedResults.Created($"/users/{user.Id}", user);
    }
}
