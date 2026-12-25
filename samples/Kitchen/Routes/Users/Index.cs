using System.ComponentModel.DataAnnotations;
using Kitchen.Data;
using Kitchen.Models;
using Microsoft.EntityFrameworkCore;

namespace Kitchen.Routes.Users;

public record CreateUser([Required, MaxLength(100)] string Name);

public static class UsersIndex
{
    public static Task<List<User>> Get(ApplicationDbContext db, CancellationToken cancellationToken) =>
        User.Query(db).OrderBy(user => user.Id).ToListAsync(cancellationToken);

    public static async Task<IResult> Post(CreateUser body, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var user = new User { Name = body.Name };
        await user.SaveAsync(db, cancellationToken);
        return TypedResults.Created($"/users/{user.Id}", user);
    }
}
