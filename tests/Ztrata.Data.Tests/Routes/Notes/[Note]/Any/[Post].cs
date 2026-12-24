namespace Ztrata.Data.Tests.Routes.Notes;

public static class AnyPostByNote
{
    public static string Get(Note note, [Unscoped] Post post) => post.Title;
}
