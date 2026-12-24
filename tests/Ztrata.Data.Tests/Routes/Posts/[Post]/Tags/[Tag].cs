namespace Ztrata.Data.Tests.Routes.Posts;

public static class TagByPost
{
    public static string Get(Post post, Tag tag) => tag.Name;
}
