using System.Security.Cryptography;
using System.Text;
using SiteBite.Core.Interfaces;

namespace SiteBite.Infrastructure.Services;

public class SessionService : ISessionService
{
    public string GetOrCreateSessionKey(
        string? sessionToken,
        Action<string> setSessionCookie)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            sessionToken = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32));

            setSessionCookie(sessionToken);
        }

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(sessionToken)));
    }
}