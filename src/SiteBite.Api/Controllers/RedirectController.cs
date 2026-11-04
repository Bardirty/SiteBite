using Microsoft.AspNetCore.Mvc;
using SiteBite.Core.Interfaces;

namespace SiteBite.Api.Controllers;

[ApiController]
public class RedirectController(ILinkService linkService) : ControllerBase
{
    [HttpGet("/{shortCode}")]
    public async Task<IActionResult> RedirectToOriginal(
        string shortCode,
        CancellationToken cancellationToken)
    {
        var link = await linkService.GetByShortCodeAsync(
            shortCode,
            cancellationToken);

        if (link is null)
            return NotFound();

        if (link.ExpiresAt.HasValue &&
            link.ExpiresAt.Value <= DateTime.UtcNow)
        {
            return NotFound();
        }

        return Redirect(link.OriginalUrl);
    }
}