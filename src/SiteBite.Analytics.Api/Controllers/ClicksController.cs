using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteBite.Analytics.Api.Contracts;
using SiteBite.Analytics.Api.Entities;
using SiteBite.Analytics.Api.Persistence;

namespace SiteBite.Analytics.Api.Controllers;

[ApiController]
[Route("api/analytics/clicks")]
public sealed class ClicksController(
    AnalyticsDbContext dbContext) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> TrackClick(
        [FromBody] ClickEventRequest request,
        CancellationToken cancellationToken)
    {
        var clickEvent = new ClickEvent
        {
            Id = Guid.NewGuid(),
            LinkId = request.LinkId,
            OccurredAtUtc = request.OccurredAtUtc,
            ReferrerDomain = request.ReferrerDomain
        };

        dbContext.ClickEvents.Add(clickEvent);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Accepted();
    }

    [HttpGet("links/{linkId:guid}/stats")]
    public async Task<ActionResult<LinkStatsResponse>> GetLinkStats(
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var last7Days = now.AddDays(-7);
        var last30Days = now.AddDays(-30);

        var query = dbContext.ClickEvents
            .Where(x => x.LinkId == linkId);

        var totalClicks = await query.CountAsync(cancellationToken);

        var clicksToday = await query
            .CountAsync(x => x.OccurredAtUtc >= todayStart, cancellationToken);

        var clicksLast7Days = await query
            .CountAsync(x => x.OccurredAtUtc >= last7Days, cancellationToken);

        var clicksLast30Days = await query
            .CountAsync(x => x.OccurredAtUtc >= last30Days, cancellationToken);

        var response = new LinkStatsResponse(
            linkId,
            totalClicks,
            clicksToday,
            clicksLast7Days,
            clicksLast30Days);

        return Ok(response);
    }

    [HttpGet("links/{linkId:guid}/stats/daily")]
    public async Task<ActionResult<IEnumerable<DailyClickStatsResponse>>> GetDailyStats(
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var startDate = today.AddDays(-29);

        var dailyStats = await dbContext.ClickEvents
            .Where(x => x.LinkId == linkId && x.OccurredAtUtc >= startDate)
            .GroupBy(x => x.OccurredAtUtc.Date)
            .Select(group => new
            {
                Date = group.Key,
                Clicks = group.Count()
            })
            .ToListAsync(cancellationToken);

        var statsByDate = dailyStats.ToDictionary(
            x => x.Date,
            x => x.Clicks);

        var result = Enumerable.Range(0, 30)
            .Select(offset =>
            {
                var date = startDate.AddDays(offset);

                return new DailyClickStatsResponse(
                    DateOnly.FromDateTime(date),
                    statsByDate.GetValueOrDefault(date, 0));
            })
            .ToList();

        return Ok(result);
    }
}