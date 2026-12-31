namespace CRM.Routes;

public static class Home
{
    public static object Get() => new { Name = "CRM", Companies = "/companies" };
}
