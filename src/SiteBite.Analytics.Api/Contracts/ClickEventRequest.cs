namespace SiteBite.Analytics.Api.Contracts;

public sealed record ClickEventRequest(
    Guid LinkId,
    DateTime OccurredAtUtc,
    string? ReferrerDomain
);