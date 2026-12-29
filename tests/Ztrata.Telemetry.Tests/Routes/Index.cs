using Ztrata.Queues;

namespace Shop.Routes;

public record Greet : IShouldQueue
{
    public Task HandleAsync() => Task.CompletedTask;
}

public static class Home
{
    public static async Task<string> Get(IQueue queue)
    {
        await new Greet().DispatchAsync(queue);
        return "ok";
    }
}
