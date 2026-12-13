using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirfieldConnectivityTests
{
    private static TaxiNodeId Node(int value) => new(value);

    private static RunwayId RunwayNumber(int value) => new(value);

    private static GateId GateNumber(int value) => new(value);

    private static TaxiEdge Edge(int from, int to) => new(Node(from), Node(to), SimulationTime.FromSeconds(20));

    private static Runway RunwayAt(int id, int node) => new(RunwayNumber(id), $"R{id}", Node(node));

    private static Gate GateAt(int id, int node) => new(GateNumber(id), $"G{id}", Node(node), AircraftSizeClass.Medium);

    private static AirfieldDraft Draft(int nodeCount, Runway[] runways, Gate[] gates, params TaxiEdge[] edges) =>
        new(
            Nodes: [.. Enumerable.Range(1, nodeCount).Select(Node)],
            Runways: runways,
            Gates: gates,
            Edges: edges);

    private static IReadOnlyList<LayoutIssue> IssuesOf(AirfieldDraft draft)
    {
        var result = Airfield.Create(draft);

        Assert.False(result.IsSuccess);
        return result.Error;
    }

    [Fact]
    public void A_runway_cut_off_from_the_only_gate_is_reported()
    {
        var issues = IssuesOf(Draft(4, [RunwayAt(1, 1), RunwayAt(2, 4)], [GateAt(1, 3)], Edge(1, 2), Edge(2, 3)));

        Assert.Equal([new RunwayCannotReachGate(RunwayNumber(2), GateNumber(1))], issues);
    }

    [Fact]
    public void Two_separate_halves_report_each_missing_link()
    {
        var issues = IssuesOf(Draft(
            4,
            [RunwayAt(1, 1), RunwayAt(2, 3)],
            [GateAt(1, 2), GateAt(2, 4)],
            Edge(1, 2),
            Edge(3, 4)));

        Assert.Equal(2, issues.Count);
        Assert.Contains(new RunwayCannotReachGate(RunwayNumber(1), GateNumber(2)), issues);
        Assert.Contains(new RunwayCannotReachGate(RunwayNumber(2), GateNumber(1)), issues);
    }

    [Fact]
    public void A_gate_no_runway_reaches_is_reported_once_and_not_per_runway()
    {
        var issues = IssuesOf(Draft(5, [RunwayAt(1, 1), RunwayAt(2, 2)], [GateAt(1, 5)], Edge(1, 2)));

        Assert.Equal([new GateCannotReachRunway(GateNumber(1))], issues);
    }

    [Fact]
    public void A_fully_connected_two_runway_layout_is_valid()
    {
        var result = Airfield.Create(Draft(
            4,
            [RunwayAt(1, 1), RunwayAt(2, 2)],
            [GateAt(1, 3), GateAt(2, 4)],
            Edge(1, 3),
            Edge(2, 3),
            Edge(3, 4)));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void A_runway_on_an_unknown_node_adds_no_connectivity_issue()
    {
        var issues = IssuesOf(Draft(3, [RunwayAt(1, 1), RunwayAt(2, 99)], [GateAt(1, 3)], Edge(1, 2), Edge(2, 3)));

        Assert.Contains(new RunwayReferencesUnknownNode(RunwayNumber(2), Node(99)), issues);
        Assert.DoesNotContain(issues, issue => issue is RunwayCannotReachGate);
    }

    [Fact]
    public void Duplicate_runway_ids_are_reported_without_throwing()
    {
        var issues = IssuesOf(Draft(4, [RunwayAt(1, 1), RunwayAt(1, 4)], [GateAt(1, 3)], Edge(1, 2), Edge(2, 3)));

        Assert.Contains(new DuplicateRunway(RunwayNumber(1)), issues);
    }

    [Fact]
    public void Random_layouts_include_ones_the_rule_rejects_and_ones_it_accepts()
    {
        var results = Enumerable.Range(1, 400).Select(seed => Airfield.Create(RandomLayouts.Draft((ulong)seed))).ToList();

        Assert.Contains(results, result => result.IsSuccess);
        Assert.Contains(results, result => !result.IsSuccess && result.Error.Any(issue => issue is RunwayCannotReachGate));
    }
}
