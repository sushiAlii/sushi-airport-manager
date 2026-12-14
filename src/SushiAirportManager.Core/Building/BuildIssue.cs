using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Building;

public abstract record BuildIssue;

public sealed record SiteRefused(SiteIssue Issue) : BuildIssue;

public sealed record NeedsReputation(int Required, int Current) : BuildIssue;

public sealed record CannotAfford(Money Price, Money Balance) : BuildIssue;
