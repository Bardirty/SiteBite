using System.Net;

namespace SiteBite.E2ETests;

public sealed class ValidationAndSecurityE2ETests
{
    [Fact]
    public async Task CreateLink_ShouldReturnBadRequestForInvalidPayloads()
    {
        await using var api = new SiteBiteApiClient();

        using var emptyBody = await api.PostRawAsync("{}", "application/json");
        using var emptyUrl = await api.PostRawAsync("{\"originalUrl\":\"\"}", "application/json");
        using var malformedUrl = await api.PostRawAsync("{\"originalUrl\":\"not-a-url\"}", "application/json");
        using var unsupportedScheme = await api.PostRawAsync("{\"originalUrl\":\"ftp://example.com/file\"}", "application/json");
        using var tooLong = await api.PostRawAsync(
            System.Text.Json.JsonSerializer.Serialize(new
            {
                originalUrl = "https://example.com/" + new string('a', 2048)
            }),
            "application/json");

        Assert.Equal(HttpStatusCode.BadRequest, emptyBody.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, emptyUrl.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, malformedUrl.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unsupportedScheme.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task CreateLink_ShouldReturnBadRequestForMalformedJson()
    {
        await using var api = new SiteBiteApiClient();

        using var response = await api.PostRawAsync("{", "application/json");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateLink_ShouldAcceptUrlAtMaximumSupportedLength()
    {
        await using var api = new SiteBiteApiClient();
        const int maximumLength = 2048;
        const string prefix = "https://example.com/";
        var url = prefix + new string('a', maximumLength - prefix.Length);

        var created = await api.CreateLinkAsync(url);

        Assert.Equal(maximumLength, created.OriginalUrl.Length);
        Assert.Equal(new Uri(url).ToString(), created.OriginalUrl);
    }

    [Fact]
    public async Task Api_ShouldReturnConfiguredSecurityHeaders()
    {
        await using var api = new SiteBiteApiClient();
        using var response = await api.GetLinksAsync();

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("default-src 'self'; frame-ancestors 'none';", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.False(response.Headers.Contains("X-Powered-By"));
        Assert.False(response.Headers.Contains("Server"));
    }

}

[CollectionDefinition("RateLimit", DisableParallelization = true)]
public sealed class RateLimitCollection { }

[Collection("RateLimit")]
public sealed class RateLimitingE2ETests
{
    [Fact]
    [Trait("Category", "RateLimit")]
    public async Task CreateLink_ShouldRejectSixthRequestWithinWindow()
    {
        await using var api = new SiteBiteApiClient();

        for (var i = 0; i < 5; i++)
        {
            var link = await api.CreateLinkAsync($"https://example.com/rate/{Guid.NewGuid():N}");
            Assert.NotEqual(Guid.Empty, link.Id);
        }

        using var sixth = await api.PostRawAsync(
            System.Text.Json.JsonSerializer.Serialize(new
            {
                originalUrl = $"https://example.com/rate/{Guid.NewGuid():N}"
            }),
            "application/json");

        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
    }
}
