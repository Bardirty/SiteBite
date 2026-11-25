using Microsoft.EntityFrameworkCore;
using SiteBite.Core.Entities;
using SiteBite.Core.Interfaces;
using SiteBite.Infrastructure.Persistence;
using SiteBite.Infrastructure.Services;

namespace SiteBite.UnitTests;

public class LinkServiceTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly LinkService _service;
    private readonly FakeShortCodeGenerator _codeGenerator;

    public LinkServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        _codeGenerator = new FakeShortCodeGenerator();

        _service = new LinkService(_context, _codeGenerator);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [Fact]
    public async Task CreateAsync_WithValidData_CreatesShortLink()
    {
        // Arrange
        const string url = "https://example.com/";
        const string sessionKey = "session-123";
        const string shortCode = "abc12345";

        _codeGenerator.AddCodes(shortCode);

        // Act
        var result = await _service.CreateAsync(url, sessionKey);

        // Assert
        Assert.Equal(url, result.OriginalUrl);
        Assert.Equal(shortCode, result.ShortCode);
        Assert.Equal(sessionKey, result.SessionKey);
        Assert.True(result.IsActive);
        Assert.NotEqual(Guid.Empty, result.Id);
    }

    [Fact]
    public async Task CreateAsync_WithValidData_SavesLinkToDatabase()
    {
        // Arrange
        _codeGenerator.AddCodes("abc12345");

        // Act
        await _service.CreateAsync(
            "https://example.com",
            "session-123");

        // Assert
        var link = await _context.ShortLinks.FirstOrDefaultAsync();

        Assert.NotNull(link);
        Assert.Equal("abc12345", link.ShortCode);
    }

    [Theory]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not-a-url")]
    [InlineData("")]
    public async Task CreateAsync_WithInvalidUrl_ThrowsArgumentException(
        string url)
    {
        // Arrange
        const string sessionKey = "session-123";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(url, sessionKey));
    }

    [Fact]
    public async Task CreateAsync_WithEmptySessionKey_ThrowsArgumentException()
    {
        // Arrange
        const string url = "https://example.com";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(url, ""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_WithInvalidSessionKey_ThrowsArgumentException(
        string? sessionKey)
    {
        // Arrange
        const string url = "https://example.com";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(url, sessionKey!));
    }

    [Fact]
    public async Task CreateAsync_WhenShortCodeAlreadyExists_GeneratesAnotherCode()
    {
        // Arrange
        _codeGenerator.AddCodes("abc12345", "xyz98765");

        var existingLink = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://old.example.com",
            ShortCode = "abc12345",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "other-session"
        };

        _context.ShortLinks.Add(existingLink);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CreateAsync(
            "https://new.example.com",
            "session-123");

        // Assert
        Assert.Equal("xyz98765", result.ShortCode);
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingIdAndCorrectSession_ReturnsLink()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com/",
            ShortCode = "abc12345",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(link.Id, "session-1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(link.Id, result.Id);
        Assert.Equal(link.ShortCode, result.ShortCode);
    }

    [Fact]
    public async Task GetByIdAsync_WithWrongSession_ReturnsNull()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com/",
            ShortCode = "abc12345",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(link.Id, "session-2");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ReturnsNull()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        // Act
        var result = await _service.GetByIdAsync(
            nonExistingId,
            "session-1");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyLinksFromCurrentSession()
    {
        // Arrange
        var link1 = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com/",
            ShortCode = "code1111",
            CreatedAt = DateTime.UtcNow.AddMinutes(-2),
            IsActive = true,
            SessionKey = "session-1"
        };

        var link2 = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://google.com/",
            ShortCode = "code2222",
            CreatedAt = DateTime.UtcNow.AddMinutes(-1),
            IsActive = true,
            SessionKey = "session-1"
        };

        var link3 = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://github.com/",
            ShortCode = "code3333",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-2"
        };

        _context.ShortLinks.AddRange(link1, link2, link3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync("session-1");

        // Assert
        Assert.Equal(2, result.Count);

        Assert.All(result, link =>
            Assert.Equal("session-1", link.SessionKey));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsLinksOrderedByCreatedAtDescending()
    {
        // Arrange
        var oldest = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://oldest.com/",
            ShortCode = "old11111",
            CreatedAt = DateTime.UtcNow.AddDays(-3),
            IsActive = true,
            SessionKey = "session-1"
        };

        var middle = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://middle.com/",
            ShortCode = "mid22222",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            IsActive = true,
            SessionKey = "session-1"
        };

        var newest = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://newest.com/",
            ShortCode = "new33333",
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.AddRange(oldest, middle, newest);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync("session-1");

        // Assert
        Assert.Equal(3, result.Count);

        Assert.Equal("new33333", result[0].ShortCode);
        Assert.Equal("mid22222", result[1].ShortCode);
        Assert.Equal("old11111", result[2].ShortCode);
    }

    [Fact]
    public async Task UpdateAsync_WithCorrectSession_UpdatesUrl()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://old.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.UpdateAsync(
            link.Id,
            "https://new.com",
            "session-1");

        // Assert
        Assert.True(result);
        Assert.Equal("https://new.com/", link.OriginalUrl);
    }

    [Fact]
    public async Task UpdateAsync_WithWrongSession_ReturnsFalse()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://old.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.UpdateAsync(
            link.Id,
            "https://new.com",
            "session-2");

        // Assert
        Assert.False(result);
        Assert.Equal("https://old.com", link.OriginalUrl);
    }

    [Theory]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not-a-url")]
    [InlineData("")]
    public async Task UpdateAsync_WithInvalidUrl_ThrowsArgumentException(
        string invalidUrl)
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://old.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateAsync(
            link.Id,
            invalidUrl,
            "session-1"));
    }

    [Fact]
    public async Task DeleteAsync_WithCorrectSession_DeletesLink()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteAsync(
            link.Id,
            "session-1");

        // Assert
        Assert.True(result);

        var deletedLink = await _context.ShortLinks.FindAsync(link.Id);
        Assert.Null(deletedLink);
    }

    [Fact]
    public async Task DeleteAsync_WithWrongSession_ReturnsFalse()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteAsync(
            link.Id,
            "session-2");

        // Assert
        Assert.False(result);

        var existingLink = await _context.ShortLinks.FindAsync(link.Id);
        Assert.NotNull(existingLink);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistingId_ReturnsFalse()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        // Act
        var result = await _service.DeleteAsync(
            nonExistingId,
            "session-1");

        // Assert
        Assert.False(result);
    }
    
    [Fact]
    public async Task GetByShortCodeAsync_WithActiveLink_ReturnsLink()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByShortCodeAsync("abc123");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(link.Id, result.Id);
        Assert.Equal("https://example.com", result.OriginalUrl);
    }
    
    [Fact]
    public async Task GetByShortCodeAsync_WithInactiveLink_ReturnsNull()
    {
        // Arrange
        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = "https://example.com",
            ShortCode = "abc123",
            CreatedAt = DateTime.UtcNow,
            IsActive = false,
            SessionKey = "session-1"
        };

        _context.ShortLinks.Add(link);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByShortCodeAsync("abc123");

        // Assert
        Assert.Null(result);
    }
    
    [Fact]
    public async Task GetByShortCodeAsync_WithNonExistingCode_ReturnsNull()
    {
        // Arrange
        // Empty db

        // Act
        var result = await _service.GetByShortCodeAsync("nonexistent");

        // Assert
        Assert.Null(result);
    }

    private class FakeShortCodeGenerator : IShortCodeGenerator
    {
        private readonly Queue<string> _codes = new();

        public void AddCodes(params string[] codes)
        {
            foreach (var code in codes)
                _codes.Enqueue(code);
        }

        public string Generate()
        {
            if (_codes.Count == 0)
                return Guid.NewGuid().ToString("N")[..8];

            return _codes.Dequeue();
        }
    }
}