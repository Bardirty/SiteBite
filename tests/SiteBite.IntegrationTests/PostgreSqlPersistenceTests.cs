using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SiteBite.Api.DTOs;

namespace SiteBite.IntegrationTests;

public class PostgreSqlPersistenceTests
{
    [Fact]
    public async Task Link_ShouldRemainAvailableAfterApiRestart()
    {
        // Arrange
        await using var environment =
            await PostgreSqlTestEnvironment.CreateAsync();

        string shortCode;

        using (var client = environment.Factory.CreateClient())
        {
            var request = new CreateLinkRequest
            {
                OriginalUrl = "https://github.com"
            };

            using var response = await client.PostAsJsonAsync(
                "/api/links",
                request);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var link = await response.Content
                .ReadFromJsonAsync<LinkResponse>();

            Assert.NotNull(link);

            shortCode = link.ShortCode;
        }

        environment.Factory.Dispose();

        using var restartedFactory =
            new PostgreSqlWebApplicationFactory(
                environment.ConnectionString);

        using var restartedClient = restartedFactory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        // Act
        using var redirectResponse = await restartedClient.GetAsync(
            $"/{shortCode}");

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            redirectResponse.StatusCode);

        Assert.Equal(
            new Uri("https://github.com/"),
            redirectResponse.Headers.Location);
    }
}