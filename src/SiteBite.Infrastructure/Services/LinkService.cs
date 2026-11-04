
using Microsoft.EntityFrameworkCore;
using SiteBite.Core.Entities;
using SiteBite.Core.Interfaces;
using SiteBite.Infrastructure.Persistence;

namespace SiteBite.Infrastructure.Services;

public class LinkService(AppDbContext context, IShortCodeGenerator codeGenerator) : ILinkService
{
    public async Task<ShortLink> CreateAsync(
        string originalUrl,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Invalid URL.", nameof(originalUrl));
        }

        string shortCode;

        do
        {
            shortCode = codeGenerator.Generate();
        }
        while (await context.ShortLinks
                   .AnyAsync(x => x.ShortCode == shortCode, cancellationToken));

        var link = new ShortLink
        {
            Id = Guid.NewGuid(),
            OriginalUrl = uri.ToString(),
            ShortCode = shortCode,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        context.ShortLinks.Add(link);

        await context.SaveChangesAsync(cancellationToken);

        return link;
    }

    public async Task<ShortLink?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await context.ShortLinks
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ShortLink>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await context.ShortLinks
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ShortLink?> GetByShortCodeAsync(
        string shortCode,
        CancellationToken cancellationToken = default)
    {
        return await context.ShortLinks
            .FirstOrDefaultAsync(
                x => x.ShortCode == shortCode && x.IsActive,
                cancellationToken);
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        string originalUrl,
        CancellationToken cancellationToken = default)
    {
        var link = await GetByIdAsync(id, cancellationToken);

        if (link is null)
            return false;

        if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Invalid URL.", nameof(originalUrl));
        }

        link.OriginalUrl = uri.ToString();

        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var link = await GetByIdAsync(id, cancellationToken);

        if (link is null)
            return false;

        context.ShortLinks.Remove(link);

        await context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
