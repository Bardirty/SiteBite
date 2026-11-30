using System.Net.Http.Json;
using SiteBite.Core.Interfaces;
using SiteBite.Core.Models;

namespace SiteBite.Infrastructure.Analytics;

public sealed class AnalyticsService(
    HttpClient httpClient) : IAnalyticsService
{
    public async Task TrackClickAsync(
        Guid linkId,
        DateTime occurredAtUtc,
        string? referrerDomain,
        CancellationToken cancellationToken)
    {
        var request = new
        {
            LinkId = linkId,
            OccurredAtUtc = occurredAtUtc,
            ReferrerDomain = referrerDomain
        };

        await httpClient.PostAsJsonAsync(
            "/api/analytics/clicks",
            request,
            cancellationToken);
    }

    public async Task<LinkStats> GetLinkStatsAsync(
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromJsonAsync<LinkStats>(
            $"/api/analytics/clicks/links/{linkId}/stats",
            cancellationToken);

        return response ?? throw new InvalidOperationException(
            "Analytics API returned an empty response.");
    }

    public async Task<IReadOnlyList<DailyClickStats>> GetDailyStatsAsync(
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromJsonAsync<List<DailyClickStats>>(
            $"/api/analytics/clicks/links/{linkId}/stats/daily",
            cancellationToken);

        return response ?? throw new InvalidOperationException(
            "Analytics API returned an empty response.");
    }
}