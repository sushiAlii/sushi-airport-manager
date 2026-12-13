using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirfieldValidationTests
{
    private static TaxiNodeId Node(int value) => new(value);

    private static TaxiEdge Edge(int from, int to, double seconds) =>
        new(Node(from), Node(to), SimulationTime.FromSeconds(seconds));

    private static Runway RunwayAt(int id, int node) => new(new RunwayId(id), $"R{id}", Node(node));

    private static Gate GateAt(int id, int node) =>
        new(new GateId(id), $"G{id}", Node(node), AircraftSizeClass.Medium);

    private static AirfieldDraft ValidDraft() => new(
        Nodes: [Node(1), Node(2), Node(3)],
        Runways: [RunwayAt(1, 1)],
        Gates: [GateAt(1, 3)],
        Edges: [Edge(1, 2, 10), Edge(2, 3, 20)]);

    private static IReadOnlyList<LayoutIssue> IssuesOf(AirfieldDraft draft)
    {
        var result = Airfield.Create(draft);

        Assert.False(result.IsSuccess);
        return result.Error;
    }

    [Fact]
    public void A_valid_draft_creates_an_airfield()
    {
        var result = Airfield.Create(ValidDraft());

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Runways);
        Assert.Single(result.Value.Gates);
        Assert.Equal(3, result.Value.Nodes.Count);
    }

    [Fact]
    public void A_draft_without_runways_is_rejected() =>
        Assert.Contains(new NoRunways(), IssuesOf(ValidDraft() with { Runways = [] }));

    [Fact]
    public void A_draft_without_gates_is_rejected() =>
        Assert.Contains(new NoGates(), IssuesOf(ValidDraft() with { Gates = [] }));

    [Fact]
    public void Duplicate_nodes_are_reported() =>
        Assert.Contains(
            new DuplicateNode(Node(2)),
            IssuesOf(ValidDraft() with { Nodes = [Node(1), Node(2), Node(2), Node(3)] }));

    [Fact]
    public void Duplicate_runway_ids_are_reported() =>
        Assert.Contains(
            new DuplicateRunway(new RunwayId(1)),
            IssuesOf(ValidDraft() with { Runways = [RunwayAt(1, 1), RunwayAt(1, 2)] }));

    [Fact]
    public void Duplicate_gate_ids_are_reported() =>
        Assert.Contains(
            new DuplicateGate(new GateId(1)),
            IssuesOf(ValidDraft() with { Gates = [GateAt(1, 3), GateAt(1, 2)] }));

    [Fact]
    public void A_runway_on_an_unknown_node_is_reported() =>
        Assert.Contains(
            new RunwayReferencesUnknownNode(new RunwayId(1), Node(99)),
            IssuesOf(ValidDraft() with { Runways = [RunwayAt(1, 99)] }));

    [Fact]
    public void A_gate_on_an_unknown_node_is_reported() =>
        Assert.Contains(
            new GateReferencesUnknownNode(new GateId(1), Node(99)),
            IssuesOf(ValidDraft() with { Gates = [GateAt(1, 99)] }));

    [Fact]
    public void An_edge_to_an_unknown_node_is_reported()
    {
        var danglingEdge = Edge(3, 99, 5);

        Assert.Contains(
            new EdgeReferencesUnknownNode(danglingEdge, Node(99)),
            IssuesOf(ValidDraft() with { Edges = [Edge(1, 2, 10), Edge(2, 3, 20), danglingEdge] }));
    }

    [Fact]
    public void A_self_loop_edge_is_reported()
    {
        var loop = Edge(2, 2, 5);

        Assert.Contains(
            new SelfLoopEdge(loop),
            IssuesOf(ValidDraft() with { Edges = [Edge(1, 2, 10), Edge(2, 3, 20), loop] }));
    }

    [Fact]
    public void An_edge_with_zero_travel_time_is_reported()
    {
        var instant = Edge(2, 3, 0);

        Assert.Contains(
            new NonPositiveTravelTime(instant),
            IssuesOf(ValidDraft() with { Edges = [Edge(1, 2, 10), instant] }));
    }

    [Fact]
    public void Two_gates_on_the_same_stand_node_are_reported() =>
        Assert.Contains(
            new SharedStandNode(Node(3)),
            IssuesOf(ValidDraft() with { Gates = [GateAt(1, 3), GateAt(2, 3)] }));

    [Fact]
    public void A_gate_that_cannot_reach_any_runway_is_reported() =>
        Assert.Contains(
            new GateCannotReachRunway(new GateId(1)),
            IssuesOf(ValidDraft() with { Edges = [Edge(1, 2, 10)] }));

    [Fact]
    public void Every_issue_is_reported_together()
    {
        var issues = IssuesOf(ValidDraft() with
        {
            Runways = [],
            Gates = [],
            Nodes = [Node(1), Node(1), Node(2), Node(3)],
        });

        Assert.Contains(new NoRunways(), issues);
        Assert.Contains(new NoGates(), issues);
        Assert.Contains(new DuplicateNode(Node(1)), issues);
    }
}
