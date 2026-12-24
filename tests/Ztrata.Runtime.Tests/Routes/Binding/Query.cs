namespace Ztrata.Runtime.Tests.Routes.Binding;

public enum Color
{
    Red,
    Green,
}

public record QueryValues(int Required, string? Text, Color Color, int Page, DateTime? Date);

public static class QueryRoute
{
    public static QueryValues Get(int required, string? text, DateTime? date, Color color = Color.Green, int page = 1) =>
        new(required, text, color, page, date);
}
