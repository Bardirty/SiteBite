using SiteBite.Core.Entities;

namespace SiteBite.Core.Interfaces;

public interface ILinkService
{
    Task<ShortLink> CreateAsync(
        string originalUrl,
        string sessionKey,
        CancellationToken cancellationToken = default);

    Task<ShortLink?> GetByIdAsync(
        Guid id,
        string sessionKey,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ShortLink>> GetAllAsync(
        string sessionKey,
        CancellationToken cancellationToken = default);

    Task<ShortLink?> GetByShortCodeAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(
        Guid id,
        string originalUrl,
        string sessionKey,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        string sessionKey,
        CancellationToken cancellationToken = default);
}