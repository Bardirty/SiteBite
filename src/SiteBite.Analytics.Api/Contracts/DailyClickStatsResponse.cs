namespace SiteBite.Analytics.Api.Contracts;

public sealed record DailyClickStatsResponse(
    DateOnly Date,
    int Clicks
);