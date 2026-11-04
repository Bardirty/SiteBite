using SiteBite.Core.Entities;

namespace SiteBite.Core.Interfaces;

public interface ILinkService
{
    Task<ShortLink> CreateAsync(
        string originalUrl,
        CancellationToken cancellationToken = default);

    Task<ShortLink?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ShortLink>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<ShortLink?> GetByShortCodeAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(
        Guid id,
        string originalUrl,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}