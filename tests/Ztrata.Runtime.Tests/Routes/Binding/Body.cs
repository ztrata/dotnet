using Microsoft.AspNetCore.Http;

namespace Ztrata.Runtime.Tests.Routes.Binding;

public record Order(string Item, int Count);

/// <summary>A concrete class with no Ztrata attribute, like a DbContext.</summary>
public class Database
{
    public string Name => "db";
}

public static class BodyRoute
{
    public static string Post(Order order, Database database) => $"{order.Count} {order.Item} in {database.Name}";

    public static async Task<string> Put(Order? order)
    {
        await Task.Yield();
        return order is null ? "none" : order.Item;
    }

    public static async Task Patch(List<Order> orders, HttpResponse response)
    {
        await Task.Yield();
        response.StatusCode = StatusCodes.Status202Accepted;
        response.Headers["X-Count"] = orders.Count.ToString();
    }
}
