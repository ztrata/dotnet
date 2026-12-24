using Microsoft.AspNetCore.Mvc.Testing;

namespace Ztrata.Runtime.Tests;

public class KitchenTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Kitchen_starts_and_responds()
    {
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal("Ztrata", body);
    }
}
