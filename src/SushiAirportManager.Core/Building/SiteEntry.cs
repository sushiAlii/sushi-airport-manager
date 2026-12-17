using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Building;

public sealed record SiteEntry(BuildSite Site, SiteState State, string Note, IReadOnlyList<BuildOption> Options);
