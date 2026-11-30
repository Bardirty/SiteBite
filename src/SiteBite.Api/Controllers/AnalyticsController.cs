using Microsoft.AspNetCore.Mvc;
using SiteBite.Core.Interfaces;
using SiteBite.Core.Models;

namespace SiteBite.Api.Controllers;

[ApiController]
[Route("api/analytics")]
public sealed class AnalyticsController(
    IAnalyticsService analyticsService) : ControllerBase
{
    [HttpGet("links/{linkId:guid}/stats")]
    public async Task<ActionResult<LinkStats>> GetLinkStats(
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var stats = await analyticsService.GetLinkStatsAsync(
            linkId,
            cancellationToken);

        return Ok(stats);
    }
    
    [HttpGet("links/{linkId:guid}/stats/daily")]
    public async Task<ActionResult<IReadOnlyList<DailyClickStats>>> GetDailyStats(
        Guid linkId,
        CancellationToken cancellationToken)
    {
        var stats = await analyticsService.GetDailyStatsAsync(
            linkId,
            cancellationToken);

        return Ok(stats);
    }
}