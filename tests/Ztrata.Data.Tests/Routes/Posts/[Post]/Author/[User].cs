namespace Ztrata.Data.Tests.Routes.Posts;

public static class AuthorByPost
{
    public static string Get(Post post, User user) => user.Name;
}
