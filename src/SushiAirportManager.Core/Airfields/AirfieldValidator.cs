using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

internal static class AirfieldValidator
{
    public static IReadOnlyList<LayoutIssue> Validate(AirfieldDraft draft)
    {
        var knownNodes = draft.Nodes.ToHashSet();

        return
        [
            .. MissingFacilities(draft),
            .. Duplicates(draft),
            .. UnknownReferences(draft, knownNodes),
            .. BadEdges(draft),
            .. SharedStandNodes(draft),
            .. UnreachableLinks(draft, knownNodes),
        ];
    }

    private static IEnumerable<LayoutIssue> MissingFacilities(AirfieldDraft draft)
    {
        if (draft.Runways.Count == 0)
        {
            yield return new NoRunways();
        }

        if (draft.Gates.Count == 0)
        {
            yield return new NoGates();
        }
    }

    private static IEnumerable<LayoutIssue> Duplicates(AirfieldDraft draft) =>
    [
        .. DuplicatedKeys(draft.Nodes, node => node).Select(node => new DuplicateNode(node)),
        .. DuplicatedKeys(draft.Runways, runway => runway.Id).Select(id => new DuplicateRunway(id)),
        .. DuplicatedKeys(draft.Gates, gate => gate.Id).Select(id => new DuplicateGate(id)),
    ];

    private static IEnumerable<TKey> DuplicatedKeys<TItem, TKey>(IEnumerable<TItem> items, Func<TItem, TKey> keyOf)
        where TKey : notnull =>
        items.GroupBy(keyOf).Where(group => group.Count() > 1).Select(group => group.Key);

    private static IEnumerable<LayoutIssue> UnknownReferences(AirfieldDraft draft, HashSet<TaxiNodeId> knownNodes) =>
    [
        .. draft.Runways
            .Where(runway => !knownNodes.Contains(runway.ThresholdNode))
            .Select(runway => new RunwayReferencesUnknownNode(runway.Id, runway.ThresholdNode)),
        .. draft.Gates
            .Where(gate => !knownNodes.Contains(gate.StandNode))
            .Select(gate => new GateReferencesUnknownNode(gate.Id, gate.StandNode)),
        .. draft.Edges.SelectMany(edge => EndpointsOf(edge)
            .Where(node => !knownNodes.Contains(node))
            .Select(node => new EdgeReferencesUnknownNode(edge, node))),
    ];

    private static IEnumerable<LayoutIssue> BadEdges(AirfieldDraft draft) =>
    [
        .. draft.Edges.Where(edge => edge.From == edge.To).Select(edge => new SelfLoopEdge(edge)),
        .. draft.Edges.Where(edge => edge.TravelTime <= SimulationTime.Zero).Select(edge => new NonPositiveTravelTime(edge)),
    ];

    private static IEnumerable<LayoutIssue> SharedStandNodes(AirfieldDraft draft) =>
        DuplicatedKeys(draft.Gates, gate => gate.StandNode).Select(node => new SharedStandNode(node));

    private static IEnumerable<LayoutIssue> UnreachableLinks(AirfieldDraft draft, HashSet<TaxiNodeId> knownNodes)
    {
        if (draft.Runways.Count == 0)
        {
            return [];
        }

        var graph = TaxiGraph.From(draft.Edges.Where(edge => IsTraversable(edge, knownNodes)));

        var reach = draft.Runways
            .Where(runway => knownNodes.Contains(runway.ThresholdNode))
            .Select(runway => (Runway: runway, Reachable: graph.ReachableFrom(runway.ThresholdNode)))
            .ToList();

        var gates = draft.Gates.Where(gate => knownNodes.Contains(gate.StandNode)).ToList();

        return
        [
            .. gates
                .Where(gate => !reach.Any(runway => runway.Reachable.Contains(gate.StandNode)))
                .Select(gate => new GateCannotReachRunway(gate.Id)),
            .. from gate in gates
               where reach.Any(runway => runway.Reachable.Contains(gate.StandNode))
               from runway in reach
               where !runway.Reachable.Contains(gate.StandNode)
               select new RunwayCannotReachGate(runway.Runway.Id, gate.Id),
        ];
    }

    private static bool IsTraversable(TaxiEdge edge, HashSet<TaxiNodeId> knownNodes) =>
        edge.From != edge.To && EndpointsOf(edge).All(knownNodes.Contains);

    private static IEnumerable<TaxiNodeId> EndpointsOf(TaxiEdge edge) => new[] { edge.From, edge.To }.Distinct();
}
