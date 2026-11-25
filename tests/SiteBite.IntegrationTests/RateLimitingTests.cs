using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SiteBite.Api.DTOs;

namespace SiteBite.IntegrationTests;

public class RateLimitingTests
{
    [Fact]
    public async Task Create_ShouldReturnTooManyRequests_AfterFiveRequests()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        // Act & Assert
        for (var i = 0; i < 5; i++)
        {
            var request = new CreateLinkRequest
            {
                OriginalUrl = $"https://example.com/{i}"
            };

            using var response = await client.PostAsJsonAsync(
                "/api/links",
                request);

            Assert.Equal(
                HttpStatusCode.Created,
                response.StatusCode);
        }

        var sixthRequest = new CreateLinkRequest
        {
            OriginalUrl = "https://example.com/sixth"
        };

        using var sixthResponse = await client.PostAsJsonAsync(
            "/api/links",
            sixthRequest);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            sixthResponse.StatusCode);
    }
}