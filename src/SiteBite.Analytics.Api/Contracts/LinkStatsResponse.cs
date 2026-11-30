namespace SiteBite.Analytics.Api.Contracts;

public sealed record LinkStatsResponse(
    Guid LinkId,
    int TotalClicks,
    int ClicksToday,
    int ClicksLast7Days,
    int ClicksLast30Days
);