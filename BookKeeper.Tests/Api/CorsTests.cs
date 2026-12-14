using System.Net.Http;

namespace BookKeeper.Tests.Api;

// The frontend runs in the browser (Blazor WebAssembly), on another address than the API.
// Before it sends the token, the browser asks the API if the frontend may call it (a preflight request).
public class CorsTests
{
    [Fact]
    public async Task Preflight_FromTheFrontend_AllowsTheOrigin()
    {
        // Arrange
        using var factory = new BookKeeperFactory();
        var client = factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/books");
        request.Headers.Add("Origin", "http://localhost:5100");
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Equal("http://localhost:5100", Assert.Single(origins));
    }
}
