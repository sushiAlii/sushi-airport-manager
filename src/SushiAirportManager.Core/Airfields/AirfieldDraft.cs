namespace SushiAirportManager.Core.Airfields;

public sealed record AirfieldDraft(
    IReadOnlyList<TaxiNodeId> Nodes,
    IReadOnlyList<Runway> Runways,
    IReadOnlyList<Gate> Gates,
    IReadOnlyList<TaxiEdge> Edges,
    IReadOnlyList<BuildSite>? Sites = null);
