using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

public sealed record BuildSite(
    SiteId Id,
    SiteKind Kind,
    string Name,
    TaxiNodeId Node,
    TaxiNodeId ConnectedTo,
    SimulationTime TaxiTime);
