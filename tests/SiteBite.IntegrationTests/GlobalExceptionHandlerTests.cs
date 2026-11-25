using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SiteBite.Api.DTOs;

namespace SiteBite.IntegrationTests;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task ExceptionHandler_ShouldReturnInternalServerError()
    {
        // Arrange
        using var factory = new MissingPublicBaseUrlFactory();
        using var client = factory.CreateClient();

        var request = new CreateLinkRequest
        {
            OriginalUrl = "https://example.com"
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/links",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);

        Assert.Equal(500, problem.Status);
        Assert.Equal("Internal Server Error", problem.Title);

        Assert.Equal(
            "An unexpected error occurred.",
            problem.Detail);

        Assert.Equal("/api/links", problem.Instance);

        Assert.Equal(
            "nosniff",
            response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    private sealed class MissingPublicBaseUrlFactory
        : SiteBiteWebApplicationFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["PublicBaseUrl"] = ""
                    });
            });
        }
    }
}