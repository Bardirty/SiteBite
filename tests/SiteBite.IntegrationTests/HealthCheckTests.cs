using System.Net;
namespace SiteBite.IntegrationTests;

public class HealthCheckTests
{
    [Fact]
    public async Task Health_ShouldReturnHealthy_WhenDatabaseIsAvailable()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/health");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", content.Trim());
    }
}