namespace SiteBite.Core.Interfaces;

public interface ISessionService
{
    string GetOrCreateSessionKey(
        string? sessionToken,
        Action<string> setSessionCookie);
}