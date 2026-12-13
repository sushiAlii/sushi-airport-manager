using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirfieldTaxiTimeTests
{
    private static TaxiNodeId Node(int value) => new(value);

    private static TaxiEdge Edge(int from, int to, double seconds) =>
        new(Node(from), Node(to), SimulationTime.FromSeconds(seconds));

    private static Airfield AirfieldWith(params TaxiEdge[] edges)
    {
        var draft = new AirfieldDraft(
            Nodes: [Node(1), Node(2), Node(3), Node(4)],
            Runways: [new Runway(new RunwayId(1), "R1", Node(1))],
            Gates: [new Gate(new GateId(1), "G1", Node(2), AircraftSizeClass.Medium)],
            Edges: [.. edges]);

        return Airfield.Create(draft).Value;
    }

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    [Fact]
    public void A_direct_edge_gives_its_travel_time()
    {
        var airfield = AirfieldWith(Edge(1, 2, 10));

        Assert.Equal(Seconds(10), airfield.ShortestTaxiTime(Node(1), Node(2)));
    }

    [Fact]
    public void Taxiways_can_be_driven_in_both_directions()
    {
        var airfield = AirfieldWith(Edge(1, 2, 10));

        Assert.Equal(Seconds(10), airfield.ShortestTaxiTime(Node(2), Node(1)));
    }

    [Fact]
    public void The_cheaper_multi_hop_route_beats_a_slow_direct_edge()
    {
        var airfield = AirfieldWith(Edge(1, 2, 10), Edge(2, 3, 10), Edge(1, 3, 50));

        Assert.Equal(Seconds(20), airfield.ShortestTaxiTime(Node(1), Node(3)));
    }

    [Fact]
    public void A_node_is_zero_seconds_from_itself()
    {
        var airfield = AirfieldWith(Edge(1, 2, 10));

        Assert.Equal(SimulationTime.Zero, airfield.ShortestTaxiTime(Node(2), Node(2)));
    }

    [Fact]
    public void A_node_with_no_route_has_no_taxi_time()
    {
        var airfield = AirfieldWith(Edge(1, 2, 10));

        Assert.Null(airfield.ShortestTaxiTime(Node(1), Node(4)));
    }

    [Fact]
    public void A_node_outside_the_airfield_has_no_taxi_time()
    {
        var airfield = AirfieldWith(Edge(1, 2, 10));

        Assert.Null(airfield.ShortestTaxiTime(Node(1), Node(99)));
        Assert.Null(airfield.ShortestTaxiTime(Node(99), Node(99)));
    }
}
