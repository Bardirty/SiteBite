using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteBite.Api.DTOs;
using SiteBite.Infrastructure.Persistence;

namespace SiteBite.IntegrationTests;

public class PostgreSqlIntegrationTests
{
    [Fact]
    public async Task CreateLink_ShouldPersistInPostgreSql()
    {
        // Arrange
        await using var environment =
            await PostgreSqlTestEnvironment.CreateAsync();

        using var client = environment.Factory.CreateClient();

        var request = new CreateLinkRequest
        {
            OriginalUrl = "https://github.com"
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/links",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);

        await using var scope = environment.Factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var savedLink = await dbContext.ShortLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == result.Id);

        Assert.NotNull(savedLink);

        Assert.Equal("https://github.com/", savedLink.OriginalUrl);
        Assert.Equal(result.ShortCode, savedLink.ShortCode);
        Assert.True(savedLink.IsActive);
    }
    
    [Fact]
    public async Task UpdateLink_ShouldPersistChangesInPostgreSql()
    {
        // Arrange
        await using var environment =
            await PostgreSqlTestEnvironment.CreateAsync();

        using var client = environment.Factory.CreateClient();

        var createRequest = new CreateLinkRequest
        {
            OriginalUrl = "https://google.com"
        };

        using var createResponse = await client.PostAsJsonAsync(
            "/api/links",
            createRequest);

        var createdLink = await createResponse.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(createdLink);

        var updateRequest = new UpdateLinkRequest
        {
            OriginalUrl = "https://github.com"
        };

        // Act
        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/links/{createdLink.Id}",
            updateRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            updateResponse.StatusCode);

        await using var scope =
            environment.Factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var updatedLink = await dbContext.ShortLinks
            .AsNoTracking()
            .SingleAsync(x => x.Id == createdLink.Id);

        Assert.Equal("https://github.com/", updatedLink.OriginalUrl);
    }
    
    [Fact]
    public async Task DeleteLink_ShouldRemoveFromPostgreSql()
    {
        // Arrange
        await using var environment =
            await PostgreSqlTestEnvironment.CreateAsync();

        using var client = environment.Factory.CreateClient();

        var createRequest = new CreateLinkRequest
        {
            OriginalUrl = "https://google.com"
        };

        using var createResponse = await client.PostAsJsonAsync(
            "/api/links",
            createRequest);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdLink = await createResponse.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(createdLink);

        // Act
        using var deleteResponse = await client.DeleteAsync(
            $"/api/links/{createdLink.Id}");

        // Assert: HTTP
        Assert.Equal(
            HttpStatusCode.NoContent,
            deleteResponse.StatusCode);

        // Assert: PostgreSQL
        await using var scope =
            environment.Factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var deletedLink = await dbContext.ShortLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == createdLink.Id);

        Assert.Null(deletedLink);
    }
}