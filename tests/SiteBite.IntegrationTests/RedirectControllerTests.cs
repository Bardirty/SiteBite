using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteBite.Api.DTOs;
using SiteBite.Infrastructure.Persistence;

namespace SiteBite.IntegrationTests;

public class RedirectControllerTests
{
    [Fact]
    public async Task Redirect_ShouldRedirectToOriginalUrl_WhenLinkExists()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        var link = await CreateLinkAsync(
            client,
            "https://google.com");

        // Act
        using var response = await client.GetAsync(
            $"/{link.ShortCode}");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Assert.Equal(
            new Uri("https://google.com/"),
            response.Headers.Location);
    }

    private static async Task<LinkResponse> CreateLinkAsync(
        HttpClient client,
        string originalUrl)
    {
        var request = new CreateLinkRequest
        {
            OriginalUrl = originalUrl
        };

        using var response = await client.PostAsJsonAsync(
            "/api/links",
            request);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<LinkResponse>();

        return result ?? throw new InvalidOperationException(
            "API returned an empty response.");
    }
    
    [Fact]
    public async Task Redirect_ShouldReturnNotFound_WhenLinkDoesNotExist()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        // Act
        using var response = await client.GetAsync(
            "/this-code-does-not-exist");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    
    [Fact]
    public async Task Redirect_ShouldReturnNotFound_WhenLinkIsExpired()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        var link = await CreateLinkAsync(
            client,
            "https://google.com");

        // Искусственно истекаем ссылку
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var entity = await dbContext.ShortLinks
                .FirstAsync(x => x.Id == link.Id);

            entity.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);

            await dbContext.SaveChangesAsync();
        }

        // Act
        using var response = await client.GetAsync(
            $"/{link.ShortCode}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    
    [Fact]
    public async Task Redirect_ShouldReturnNotFound_WhenLinkIsInactive()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        var link = await CreateLinkAsync(
            client,
            "https://google.com");

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var entity = await dbContext.ShortLinks
                .FirstAsync(x => x.Id == link.Id);

            entity.IsActive = false;

            await dbContext.SaveChangesAsync();
        }

        // Act
        using var response = await client.GetAsync(
            $"/{link.ShortCode}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}