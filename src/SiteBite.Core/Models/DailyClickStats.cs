namespace SiteBite.Core.Models;

public sealed record DailyClickStats(
    DateOnly Date,
    int Clicks
);
