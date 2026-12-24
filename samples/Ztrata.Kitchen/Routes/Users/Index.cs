using System.ComponentModel.DataAnnotations;
using Ztrata.Kitchen.Jobs;
using Ztrata.Kitchen.Services;
using Ztrata.Queues;

namespace Ztrata.Kitchen.Routes.Users;

public record CreateUser([Required, MaxLength(100)] string Name);

public static class UsersIndex
{
    public static IReadOnlyList<User> Get(string? search, IUserRepository users) => users.All(search);

    public static async Task<IResult> Post(CreateUser body, IUserRepository users, IQueue queue)
    {
        var user = users.Add(body.Name);
        await new SendWelcomeEmail(user.Id).DispatchAsync(queue);
        return TypedResults.Created($"/users/{user.Id}", user);
    }
}
