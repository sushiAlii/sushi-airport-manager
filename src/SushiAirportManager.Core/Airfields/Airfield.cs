using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

public sealed class Airfield
{
    private readonly TaxiGraph _graph;
    private readonly HashSet<TaxiNodeId> _knownNodes;

    private Airfield(AirfieldDraft draft)
    {
        Nodes = [.. draft.Nodes];
        Runways = [.. draft.Runways];
        Gates = [.. draft.Gates];
        Taxiways = [.. draft.Edges];
        _graph = TaxiGraph.From(draft.Edges);
        _knownNodes = [.. draft.Nodes];
    }

    public IReadOnlyList<TaxiNodeId> Nodes { get; }

    public IReadOnlyList<Runway> Runways { get; }

    public IReadOnlyList<Gate> Gates { get; }

    public IReadOnlyList<TaxiEdge> Taxiways { get; }

    public TaxiRoute? ShortestTaxiRoute(TaxiNodeId from, TaxiNodeId to) =>
        _knownNodes.Contains(from) && _knownNodes.Contains(to) ? _graph.ShortestRoute(from, to) : null;

    public SimulationTime? ShortestTaxiTime(TaxiNodeId from, TaxiNodeId to) =>
        ShortestTaxiRoute(from, to)?.Duration;

    public static Result<Airfield, IReadOnlyList<LayoutIssue>> Create(AirfieldDraft draft)
    {
        var issues = AirfieldValidator.Validate(draft);

        return issues.Count == 0
            ? Result<Airfield, IReadOnlyList<LayoutIssue>>.Success(new Airfield(draft))
            : Result<Airfield, IReadOnlyList<LayoutIssue>>.Failure(issues);
    }
}
