using System.Net;
namespace SiteBite.IntegrationTests;

public class SecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task SecurityHeaders_ShouldBePresentInResponse()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            "nosniff",
            response.Headers.GetValues("X-Content-Type-Options").Single());

        Assert.Equal(
            "DENY",
            response.Headers.GetValues("X-Frame-Options").Single());

        Assert.Equal(
            "strict-origin-when-cross-origin",
            response.Headers.GetValues("Referrer-Policy").Single());

        Assert.Equal(
            "default-src 'self'; frame-ancestors 'none';",
            response.Headers.GetValues("Content-Security-Policy").Single());

        Assert.False(response.Headers.Contains("X-Powered-By"));
        Assert.False(response.Headers.Contains("Server"));
    }
}