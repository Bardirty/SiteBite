using Microsoft.AspNetCore.Mvc;
using SiteBite.Api.DTOs;
using SiteBite.Core.Interfaces;
using Microsoft.AspNetCore.RateLimiting;
using SiteBite.Core.Entities;

namespace SiteBite.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LinksController(
    ILinkService linkService,
    ISessionService sessionService,
    IConfiguration configuration,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("create-link")]
    public async Task<ActionResult<LinkResponse>> Create(
        CreateLinkRequest request,
        CancellationToken cancellationToken)
    {
        var link = await linkService.CreateAsync(
            request.OriginalUrl,
            GetSessionKey(),
            cancellationToken);

        var response = MapToResponse(link);

        return CreatedAtAction(
            nameof(GetById),
            new { id = link.Id },
            response);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LinkResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var links = await linkService.GetAllAsync(
            GetSessionKey(),
            cancellationToken);

        var response = links.Select(MapToResponse).ToList();

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LinkResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var link = await linkService.GetByIdAsync(
            id,
            GetSessionKey(),
            cancellationToken);

        if (link is null)
            return NotFound();

        return Ok(MapToResponse(link));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateLinkRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await linkService.UpdateAsync(
            id,
            request.OriginalUrl,
            GetSessionKey(),
            cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await linkService.DeleteAsync(
            id,
            GetSessionKey(),
            cancellationToken);

        if (!deleted)
            return NotFound();

        return NoContent();
    }

    private LinkResponse MapToResponse(ShortLink link)
    {
        var publicBaseUrl = configuration["PublicBaseUrl"]?.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(publicBaseUrl))
            throw new InvalidOperationException(
                "PublicBaseUrl is not configured.");

        var shortUrl = $"{publicBaseUrl}/{link.ShortCode}";

        return new LinkResponse
        {
            Id = link.Id,
            OriginalUrl = link.OriginalUrl,
            ShortCode = link.ShortCode,
            ShortUrl = shortUrl,
            CreatedAt = link.CreatedAt,
            ExpiresAt = link.ExpiresAt,
            IsActive = link.IsActive
        };
    }

    private string GetSessionKey()
    {
        Request.Cookies.TryGetValue("sitebite_session", out var sessionToken);

        return sessionService.GetOrCreateSessionKey(
            sessionToken,
            token => Response.Cookies.Append(
                "sitebite_session",
                token,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = !environment.IsDevelopment(),
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    Expires = DateTimeOffset.UtcNow.AddDays(365)
                }));
    }
}