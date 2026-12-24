using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Ztrata.Inertia;

// Not in the Ztrata namespace, where "Inertia" would mean the namespace instead of the class.
namespace Shop.Routes.Items;

public record Line([Range(1, 5)] int Count);

public record NewItem([Required, MaxLength(10)] string Name, int Price = 1, List<Line>? Lines = null);

[JsonDerivedType(typeof(Circle), "circle")]
public abstract record Shape;

public record Circle(int Radius) : Shape;

public static class ItemsIndex
{
    public static InertiaResult Get([Range(1, 100)] int page = 1) => Inertia.Render("Items/Index", new
    {
        Page = page,
        Text = "</script><b>",
        Shape = (Shape)new Circle(2),
        Numbers = CountAsync(),
        Secret = Inertia.Optional(() => "secret"),
        Slow = Inertia.Defer(async () =>
        {
            await Task.Yield();
            return "slow";
        }),
        Chart = Inertia.Defer(() => 7, "charts"),
        Now = Inertia.Always("now"),
    });

    public static IResult Post(NewItem item) => TypedResults.Redirect($"/items#{item.Name}");

    public static IResult Put() => TypedResults.Redirect("/items");

    public static IResult Delete() => Inertia.Location("https://example.com/bye");

    private static async IAsyncEnumerable<int> CountAsync()
    {
        yield return 1;
        await Task.Yield();
        yield return 2;
    }
}
