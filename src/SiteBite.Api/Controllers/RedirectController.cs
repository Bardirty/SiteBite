using Microsoft.AspNetCore.Mvc;
using SiteBite.Core.Interfaces;

namespace SiteBite.Api.Controllers;

[ApiController]
public class RedirectController(
    ILinkService linkService,
    IAnalyticsService analyticsService) : ControllerBase
{
    [HttpGet("/{shortCode}")]
    public async Task<IActionResult> RedirectToOriginal(
        string shortCode,
        CancellationToken cancellationToken)
    {
        var link = await linkService.GetByShortCodeAsync(shortCode, cancellationToken);

        if (link is null)
            return NotFound();

        if (link.ExpiresAt.HasValue && link.ExpiresAt.Value <= DateTime.UtcNow)
            return NotFound();

        try
        {
            var referrerDomain = Request.Headers.Referer
                .ToString();

            if (Uri.TryCreate(referrerDomain, UriKind.Absolute, out var referrerUri))
                referrerDomain = referrerUri.Host;
            else
                referrerDomain = null;

            await analyticsService.TrackClickAsync(
                link.Id,
                DateTime.UtcNow,
                referrerDomain,
                cancellationToken);
        }
        catch
        {
        }

        return Redirect(link.OriginalUrl);
    }
}