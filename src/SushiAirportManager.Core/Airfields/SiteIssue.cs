namespace SushiAirportManager.Core.Airfields;

public abstract record SiteIssue;

public sealed record UnknownSite(SiteId Site) : SiteIssue;

public sealed record SiteAlreadyBuilt(SiteId Site) : SiteIssue;

public sealed record SiteNotConnected(SiteId Site, TaxiNodeId MissingNode) : SiteIssue;

public sealed record GateSizeRequired(SiteId Site) : SiteIssue;

public sealed record LayoutBroken(IReadOnlyList<LayoutIssue> Issues) : SiteIssue;
