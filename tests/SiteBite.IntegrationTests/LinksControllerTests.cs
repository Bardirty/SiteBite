using System.Net;
using System.Net.Http.Json;
using SiteBite.Api.DTOs;

namespace SiteBite.IntegrationTests;

public class LinksControllerTests
{
    [Fact]
    public async Task Create_ShouldReturnCreatedLink()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new CreateLinkRequest
        {
            OriginalUrl = "https://google.com"
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/links",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(result);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("https://google.com/", result.OriginalUrl);

        Assert.NotEmpty(result.ShortCode);

        Assert.Equal(
            $"https://sitebite.test/{result.ShortCode}",
            result.ShortUrl);

        Assert.True(result.IsActive);

        Assert.True(
            response.Headers.TryGetValues("Set-Cookie", out var cookies));

        Assert.Contains(
            cookies!,
            cookie => cookie.StartsWith(
                "sitebite_session=",
                StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetAll_ShouldReturnLinksFromCurrentSession()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        var createdLink = await CreateLinkAsync(
            client,
            "https://google.com");

        // Act
        using var response = await client.GetAsync("/api/links");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var links = await response.Content
            .ReadFromJsonAsync<List<LinkResponse>>();

        Assert.NotNull(links);
        Assert.Single(links);

        Assert.Equal(createdLink.Id, links[0].Id);
        Assert.Equal(createdLink.ShortCode, links[0].ShortCode);
    }

    [Fact]
    public async Task GetById_ShouldReturnLink_WhenLinkExists()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        var createdLink = await CreateLinkAsync(
            client,
            "https://github.com");

        // Act
        using var response = await client.GetAsync(
            $"/api/links/{createdLink.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(result);
        Assert.Equal(createdLink.Id, result.Id);
        Assert.Equal(createdLink.OriginalUrl, result.OriginalUrl);
        Assert.Equal(createdLink.ShortCode, result.ShortCode);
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
    public async Task Links_ShouldBeIsolatedBetweenDifferentSessions()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var clientA = factory.CreateClient();
        using var clientB = factory.CreateClient();

        var linkA = await CreateLinkAsync(
            clientA,
            "https://google.com");

        using var responseB = await clientB.GetAsync("/api/links");

        // Assert
        Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);

        var linksB = await responseB.Content
            .ReadFromJsonAsync<List<LinkResponse>>();

        Assert.NotNull(linksB);
        Assert.Empty(linksB);

        using var responseBGet = await clientB.GetAsync(
            $"/api/links/{linkA.Id}");

        Assert.Equal(HttpStatusCode.NotFound, responseBGet.StatusCode);

        using var responseA = await clientA.GetAsync("/api/links");

        var linksA = await responseA.Content
            .ReadFromJsonAsync<List<LinkResponse>>();

        Assert.NotNull(linksA);
        Assert.Single(linksA);
        Assert.Equal(linkA.Id, linksA[0].Id);
    }
    
    [Fact]
    public async Task Update_ShouldModifyLink_WhenUserOwnsLink()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        var link = await CreateLinkAsync(
            client,
            "https://google.com");

        var request = new UpdateLinkRequest
        {
            OriginalUrl = "https://github.com"
        };

        // Act
        using var response = await client.PutAsJsonAsync(
            $"/api/links/{link.Id}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var getResponse = await client.GetAsync(
            $"/api/links/{link.Id}");

        var updatedLink = await getResponse.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(updatedLink);
        Assert.Equal("https://github.com/", updatedLink.OriginalUrl);
    }
    
    [Fact]
    public async Task Update_ShouldReturnNotFound_WhenUserDoesNotOwnLink()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var clientA = factory.CreateClient();
        using var clientB = factory.CreateClient();

        var link = await CreateLinkAsync(
            clientA,
            "https://google.com");

        var request = new UpdateLinkRequest
        {
            OriginalUrl = "https://github.com"
        };

        // Act
        using var response = await clientB.PutAsJsonAsync(
            $"/api/links/{link.Id}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var getResponse = await clientA.GetAsync(
            $"/api/links/{link.Id}");

        var originalLink = await getResponse.Content
            .ReadFromJsonAsync<LinkResponse>();

        Assert.NotNull(originalLink);
        Assert.Equal("https://google.com/", originalLink.OriginalUrl);
    }
    
    [Fact]
    public async Task Delete_ShouldRemoveLink_WhenUserOwnsLink()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();
        using var client = factory.CreateClient();

        var link = await CreateLinkAsync(
            client,
            "https://google.com");

        // Act
        using var response = await client.DeleteAsync(
            $"/api/links/{link.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var getResponse = await client.GetAsync(
            $"/api/links/{link.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
    
    [Fact]
    public async Task Delete_ShouldReturnNotFound_WhenUserDoesNotOwnLink()
    {
        // Arrange
        using var factory = new SiteBiteWebApplicationFactory();

        using var clientA = factory.CreateClient();
        using var clientB = factory.CreateClient();

        var link = await CreateLinkAsync(
            clientA,
            "https://google.com");

        // Act
        using var response = await clientB.DeleteAsync(
            $"/api/links/{link.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var getResponse = await clientA.GetAsync(
            $"/api/links/{link.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }
}