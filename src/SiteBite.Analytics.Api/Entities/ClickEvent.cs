namespace SiteBite.Analytics.Api.Entities;

public sealed class ClickEvent
{
    public Guid Id { get; set; }

    public Guid LinkId { get; set; }

    public DateTime OccurredAtUtc { get; set; }

    public string? ReferrerDomain { get; set; }
}