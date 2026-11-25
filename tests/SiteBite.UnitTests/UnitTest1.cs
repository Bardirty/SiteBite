
using System.Security.Cryptography;
using System.Text;
using SiteBite.Infrastructure.Services;

namespace SiteBite.UnitTests;

public class SessionServiceTests
{
    private readonly SessionService _sessionService = new();

    [Fact]
    public void GetOrCreateSessionKey_WhenTokenExists_ReturnsSha256Hash()
    {
        // Arrange
        const string token = "existing-session-token";

        // Act
        var result = _sessionService.GetOrCreateSessionKey(
            token,
            _ => { });

        // Assert
        var expectedHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        Assert.Equal(expectedHash, result);
    }

    [Fact]
    public void GetOrCreateSessionKey_WhenTokenExists_DoesNotSetCookie()
    {
        // Arrange
        const string token = "existing-session-token";
        var cookieWasSet = false;

        // Act
        _sessionService.GetOrCreateSessionKey(
            token,
            _ => cookieWasSet = true);

        // Assert
        Assert.False(cookieWasSet);
    }

    [Fact]
    public void GetOrCreateSessionKey_WhenTokenIsNull_GeneratesTokenAndSetsCookie()
    {
        // Arrange
        string? generatedToken = null;

        // Act
        var result = _sessionService.GetOrCreateSessionKey(
            null,
            token => generatedToken = token);

        // Assert
        Assert.NotNull(generatedToken);
        Assert.Equal(64, generatedToken.Length);
        Assert.Matches("^[0-9A-F]{64}$", generatedToken);

        var expectedHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(generatedToken)));

        Assert.Equal(expectedHash, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void GetOrCreateSessionKey_WhenTokenIsEmptyOrWhitespace_GeneratesNewToken(
        string token)
    {
        // Arrange
        string? generatedToken = null;

        // Act
        var result = _sessionService.GetOrCreateSessionKey(
            token,
            value => generatedToken = value);

        // Assert
        Assert.NotNull(generatedToken);
        Assert.Equal(64, generatedToken.Length);

        var expectedHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(generatedToken)));

        Assert.Equal(expectedHash, result);
    }

    [Fact]
    public void GetOrCreateSessionKey_GeneratedToken_IsNotReturnedDirectly()
    {
        // Arrange
        string? generatedToken = null;

        // Act
        var result = _sessionService.GetOrCreateSessionKey(
            null,
            token => generatedToken = token);

        // Assert
        Assert.NotNull(generatedToken);
        Assert.NotEqual(generatedToken, result);
    }

    [Fact]
    public void GetOrCreateSessionKey_WhenTokenIsMissing_GeneratesDifferentTokens()
    {
        // Arrange
        string? firstToken = null;
        string? secondToken = null;

        // Act
        _sessionService.GetOrCreateSessionKey(
            null,
            token => firstToken = token);

        _sessionService.GetOrCreateSessionKey(
            null,
            token => secondToken = token);

        // Assert
        Assert.NotEqual(firstToken, secondToken);
    }
}
