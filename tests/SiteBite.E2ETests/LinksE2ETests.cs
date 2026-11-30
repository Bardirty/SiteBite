using System.Net;
using System.Net.Http.Json;

namespace SiteBite.E2ETests;

public sealed class LinksE2ETests
{
    [Fact]
    public async Task CreateLink_ShouldReturnLinkWithShortCodeAndPublicUrl()
    {
        await using var api = new SiteBiteApiClient();
        var originalUrl = $"https://example.com/{Guid.NewGuid():N}";

        var link = await api.CreateLinkAsync(originalUrl);

        Assert.NotEqual(Guid.Empty, link.Id);
        Assert.Equal(new Uri(originalUrl).ToString(), link.OriginalUrl);
        Assert.False(string.IsNullOrWhiteSpace(link.ShortCode));
        var publicBaseUrl = Environment.GetEnvironmentVariable("SITEBITE_PUBLIC_BASE_URL")
                            ?? "http://localhost:8081";
        Assert.Equal($"{publicBaseUrl.TrimEnd('/')}/{link.ShortCode}", link.ShortUrl);
        Assert.True(link.IsActive);
    }

    [Fact]
    public async Task GetLink_ShouldReturnLinkFromCurrentSession()
    {
        await using var api = new SiteBiteApiClient();
        var created = await api.CreateLinkAsync("https://example.com/get");

        using var response = await api.GetLinkAsync(created.Id);
        var fetched = await response.Content.ReadFromJsonAsync<LinkResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal(created.ShortCode, fetched.ShortCode);
        Assert.Equal(created.OriginalUrl, fetched.OriginalUrl);
    }

    [Fact]
    public async Task GetLinks_ShouldReturnOnlyLinksFromCurrentSession()
    {
        await using var api = new SiteBiteApiClient();
        var created = await api.CreateLinkAsync("https://example.com/list");

        using var response = await api.GetLinksAsync();
        var links = await response.Content.ReadFromJsonAsync<List<LinkResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(links);
        Assert.Contains(links, item => item.Id == created.Id);
    }

    [Fact]
    public async Task UpdateLink_ShouldPersistChangedOriginalUrl()
    {
        await using var api = new SiteBiteApiClient();
        var created = await api.CreateLinkAsync("https://example.com/before");
        var updatedUrl = $"https://example.org/{Guid.NewGuid():N}";

        using var update = await api.UpdateLinkAsync(created.Id, updatedUrl);
        using var get = await api.GetLinkAsync(created.Id);
        var updated = await get.Content.ReadFromJsonAsync<LinkResponse>();

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(new Uri(updatedUrl).ToString(), updated.OriginalUrl);
        Assert.Equal(created.ShortCode, updated.ShortCode);
    }

    [Fact]
    public async Task DeleteLink_ShouldRemoveLinkFromApiAndRedirects()
    {
        await using var api = new SiteBiteApiClient();
        var created = await api.CreateLinkAsync("https://example.com/delete");

        using var delete = await api.DeleteLinkAsync(created.Id);
        using var get = await api.GetLinkAsync(created.Id);
        using var redirect = await api.RedirectAsync(created.ShortCode);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, redirect.StatusCode);
    }

    [Fact]
    public async Task GetUpdateAndDelete_ShouldReturnNotFoundForUnknownLink()
    {
        await using var api = new SiteBiteApiClient();
        var missingId = Guid.NewGuid();

        using var get = await api.GetLinkAsync(missingId);
        using var update = await api.UpdateLinkAsync(missingId, "https://example.com");
        using var delete = await api.DeleteLinkAsync(missingId);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }
}
