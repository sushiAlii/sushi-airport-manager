using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Replay;

internal sealed class AirfieldRoutes
{
    private readonly Airfield _airfield;

    public AirfieldRoutes(Airfield airfield)
    {
        _airfield = airfield;
        Runways = airfield.Runways.ToDictionary(runway => runway.Id);
        Gates = airfield.Gates.ToDictionary(gate => gate.Id);
    }

    public IReadOnlyDictionary<RunwayId, Runway> Runways { get; }

    public IReadOnlyDictionary<GateId, Gate> Gates { get; }

    public TaxiNodeId NearestThreshold(TaxiNodeId stand) =>
        _airfield.Runways
            .MinBy(runway => RouteBetween(runway.ThresholdNode, stand).Duration.Milliseconds)!
            .ThresholdNode;

    public TaxiRoute RouteBetween(TaxiNodeId from, TaxiNodeId to) =>
        _airfield.ShortestTaxiRoute(from, to)
        ?? throw new InvalidOperationException($"The taxi network has no route from node {from.Value} to node {to.Value}.");
}
