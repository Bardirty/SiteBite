using System.Net;
using System.Net.Http.Json;

namespace SiteBite.E2ETests;

public sealed class SessionIsolationE2ETests
{
    [Fact]
    public async Task Links_ShouldBeIsolatedAcrossIndependentCookieContainers()
    {
        await using var owner = new SiteBiteApiClient();
        await using var otherSession = new SiteBiteApiClient();
        var link = await owner.CreateLinkAsync("https://example.com/private-session");

        using var ownerGet = await owner.GetLinkAsync(link.Id);
        using var otherGet = await otherSession.GetLinkAsync(link.Id);
        using var otherList = await otherSession.GetLinksAsync();
        using var otherUpdate = await otherSession.UpdateLinkAsync(link.Id, "https://example.org/changed");
        using var otherDelete = await otherSession.DeleteLinkAsync(link.Id);
        var otherLinks = await otherList.Content.ReadFromJsonAsync<List<LinkResponse>>();

        Assert.Equal(HttpStatusCode.OK, ownerGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherGet.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherList.StatusCode);
        Assert.NotNull(otherLinks);
        Assert.DoesNotContain(otherLinks, item => item.Id == link.Id);
        Assert.Equal(HttpStatusCode.NotFound, otherUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherDelete.StatusCode);

        using var ownerStillHasLink = await owner.GetLinkAsync(link.Id);
        Assert.Equal(HttpStatusCode.OK, ownerStillHasLink.StatusCode);
    }
}
