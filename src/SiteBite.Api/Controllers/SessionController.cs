using Microsoft.AspNetCore.Mvc;
using SiteBite.Core.Interfaces;

namespace SiteBite.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SessionController(ISessionService sessionService) : ControllerBase
{
    private const string CookieName = "sitebite_session";

    [HttpGet]
    public IActionResult GetSession()
    {
        Request.Cookies.TryGetValue(CookieName, out var sessionToken);

        var sessionKey = sessionService.GetOrCreateSessionKey(
            sessionToken,
            token => Response.Cookies.Append(
                CookieName,
                token,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = !HttpContext.RequestServices
                        .GetRequiredService<IWebHostEnvironment>()
                        .IsDevelopment(),
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    Expires = DateTimeOffset.UtcNow.AddDays(365)
                }));

        return Ok(new { sessionActive = true });
    }
}