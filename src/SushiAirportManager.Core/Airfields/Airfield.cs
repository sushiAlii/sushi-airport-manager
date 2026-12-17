using SushiAirportManager.Core.Aircraft;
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
        Sites = [.. draft.Sites ?? []];
        _graph = TaxiGraph.From(draft.Edges);
        _knownNodes = [.. draft.Nodes];
    }

    public IReadOnlyList<TaxiNodeId> Nodes { get; }

    public IReadOnlyList<Runway> Runways { get; }

    public IReadOnlyList<Gate> Gates { get; }

    public IReadOnlyList<TaxiEdge> Taxiways { get; }

    public IReadOnlyList<BuildSite> Sites { get; }

    public TaxiRoute? ShortestTaxiRoute(TaxiNodeId from, TaxiNodeId to) =>
        _knownNodes.Contains(from) && _knownNodes.Contains(to) ? _graph.ShortestRoute(from, to) : null;

    public SimulationTime? ShortestTaxiTime(TaxiNodeId from, TaxiNodeId to) =>
        ShortestTaxiRoute(from, to)?.Duration;

    public bool IsBuilt(SiteId site) =>
        SiteOf(site) is { } found && _knownNodes.Contains(found.Node);

    public bool IsAvailable(SiteId site) =>
        SiteOf(site) is { } found && !_knownNodes.Contains(found.Node) && _knownNodes.Contains(found.ConnectedTo);

    public Result<Airfield, SiteIssue> With(SiteId site, AircraftSizeClass? gateSize)
    {
        var issue = RefusalFor(site, gateSize);

        return issue is not null
            ? Result<Airfield, SiteIssue>.Failure(issue)
            : Grow(SiteOf(site)!, gateSize);
    }

    public static Result<Airfield, IReadOnlyList<LayoutIssue>> Create(AirfieldDraft draft)
    {
        var issues = AirfieldValidator.Validate(draft);

        return issues.Count == 0
            ? Result<Airfield, IReadOnlyList<LayoutIssue>>.Success(new Airfield(draft))
            : Result<Airfield, IReadOnlyList<LayoutIssue>>.Failure(issues);
    }

    private BuildSite? SiteOf(SiteId site) => Sites.FirstOrDefault(candidate => candidate.Id == site);

    private SiteIssue? RefusalFor(SiteId site, AircraftSizeClass? gateSize) =>
        SiteOf(site) switch
        {
            null => new UnknownSite(site),
            { } found when _knownNodes.Contains(found.Node) => new SiteAlreadyBuilt(site),
            { } found when !_knownNodes.Contains(found.ConnectedTo) => new SiteNotConnected(site, found.ConnectedTo),
            { Kind: SiteKind.Gate } when gateSize is not { } size || !Enum.IsDefined(size) => new GateSizeRequired(site),
            _ => null,
        };

    private Result<Airfield, SiteIssue> Grow(BuildSite site, AircraftSizeClass? gateSize)
    {
        var created = Create(new AirfieldDraft(
            [.. Nodes, site.Node],
            Runways,
            site.Kind == SiteKind.Gate ? [.. Gates, NewGate(site, gateSize!.Value)] : Gates,
            [.. Taxiways, new TaxiEdge(site.ConnectedTo, site.Node, site.TaxiTime)],
            Sites));

        return created.IsSuccess
            ? Result<Airfield, SiteIssue>.Success(created.Value)
            : Result<Airfield, SiteIssue>.Failure(new LayoutBroken(created.Error));
    }

    private Gate NewGate(BuildSite site, AircraftSizeClass size) =>
        new(new GateId(Gates.Max(gate => gate.Id.Value) + 1), site.Name, site.Node, size);
}
