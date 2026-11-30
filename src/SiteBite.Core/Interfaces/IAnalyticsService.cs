using SiteBite.Core.Models;

namespace SiteBite.Core.Interfaces;

public interface IAnalyticsService
{
    Task TrackClickAsync(
        Guid linkId,
        DateTime occurredAtUtc,
        string? referrerDomain,
        CancellationToken cancellationToken);

    Task<LinkStats> GetLinkStatsAsync(
        Guid linkId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<DailyClickStats>> GetDailyStatsAsync(
        Guid linkId,
        CancellationToken cancellationToken);
}