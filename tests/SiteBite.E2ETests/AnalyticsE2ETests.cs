using System.Net;
using System.Net.Http.Json;

namespace SiteBite.E2ETests;

public sealed class AnalyticsE2ETests
{
    [Fact]
    public async Task Redirects_ShouldPersistClicksAndReturnLinkAndDailyStatistics()
    {
        await using var api = new SiteBiteApiClient();
        var link = await api.CreateLinkAsync("https://example.com/analytics");

        for (var click = 0; click < 2; click++)
        {
            using var redirect = await api.RedirectAsync(link.ShortCode);
            Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        }

        using var statsResponse = await api.GetStatsAsync(link.Id);
        var stats = await statsResponse.Content.ReadFromJsonAsync<LinkStatsResponse>();

        using var dailyResponse = await api.GetDailyStatsAsync(link.Id);
        var daily = await dailyResponse.Content.ReadFromJsonAsync<List<DailyClickStatsResponse>>();

        Assert.Equal(HttpStatusCode.OK, statsResponse.StatusCode);
        Assert.NotNull(stats);
        Assert.Equal(link.Id, stats.LinkId);
        Assert.Equal(2, stats.TotalClicks);
        Assert.InRange(stats.ClicksToday, 1, 2);
        Assert.Equal(2, stats.ClicksLast7Days);
        Assert.Equal(2, stats.ClicksLast30Days);

        Assert.Equal(HttpStatusCode.OK, dailyResponse.StatusCode);
        Assert.NotNull(daily);
        Assert.Equal(30, daily.Count);
        Assert.Equal(2, daily.Sum(day => day.Clicks));
    }
}
