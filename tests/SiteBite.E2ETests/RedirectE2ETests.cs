using System.Net;

namespace SiteBite.E2ETests;

public sealed class RedirectE2ETests
{
    [Fact]
    public async Task Redirect_ShouldReturnTemporaryRedirectToOriginalUrl()
    {
        await using var api = new SiteBiteApiClient();
        var link = await api.CreateLinkAsync("https://example.com/redirect");

        using var response = await api.RedirectAsync(link.ShortCode);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(new Uri(link.OriginalUrl), response.Headers.Location);
    }

    [Fact]
    public async Task Redirect_ShouldReturnNotFoundForUnknownCode()
    {
        await using var api = new SiteBiteApiClient();

        using var response = await api.RedirectAsync($"missing-{Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
