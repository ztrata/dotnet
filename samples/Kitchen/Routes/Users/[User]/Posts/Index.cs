using System.ComponentModel.DataAnnotations;
using Kitchen.Data;
using Kitchen.Models;
using Microsoft.EntityFrameworkCore;

namespace Kitchen.Routes.Users.Posts;

public record CreatePost([Required, MaxLength(200)] string Title, [Required] string Body);

public static class PostsIndex
{
    public static Task<List<Post>> Get(User user, ApplicationDbContext db, CancellationToken cancellationToken) =>
        db.Posts.Where(post => post.UserId == user.Id).OrderBy(post => post.Id).ToListAsync(cancellationToken);

    public static async Task<IResult> Post(User user, CreatePost body, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var post = new Post { UserId = user.Id, Title = body.Title, Body = body.Body };
        await post.SaveAsync(db, cancellationToken);
        return TypedResults.Created($"/users/{user.Id}/posts/{post.Id}", post);
    }
}
