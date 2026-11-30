namespace SiteBite.Core.Models;

public sealed record LinkStats(
    Guid LinkId,
    int TotalClicks,
    int ClicksToday,
    int ClicksLast7Days,
    int ClicksLast30Days
);