using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TaxiRouteTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static TaxiNodeId Node(int value) => new(value);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static TaxiRoute RouteBetween(int from, int to) => _airfield.ShortestTaxiRoute(Node(from), Node(to))!;

    [Fact]
    public void A_route_lists_every_node_it_passes_through()
    {
        Assert.Equal([Node(1), Node(2), Node(4)], RouteBetween(1, 4).Nodes);
        Assert.Equal([Node(4), Node(2), Node(3), Node(6)], RouteBetween(4, 6).Nodes);
        Assert.Equal([Node(6), Node(3), Node(7)], RouteBetween(6, 7).Nodes);
    }

    [Fact]
    public void A_route_lists_the_time_of_each_leg_and_their_total()
    {
        var route = RouteBetween(4, 6);

        Assert.Equal([Seconds(25), Seconds(20), Seconds(25)], route.LegTimes);
        Assert.Equal(Seconds(70), route.Duration);
    }

    [Fact]
    public void A_route_takes_exactly_as_long_as_the_shortest_taxi_time()
    {
        foreach (var from in _airfield.Nodes)
        {
            foreach (var to in _airfield.Nodes)
            {
                Assert.Equal(_airfield.ShortestTaxiTime(from, to), _airfield.ShortestTaxiRoute(from, to)!.Duration);
            }
        }
    }

    [Fact]
    public void A_route_to_the_same_node_has_one_node_and_no_duration()
    {
        var route = RouteBetween(2, 2);

        Assert.Equal([Node(2)], route.Nodes);
        Assert.Empty(route.LegTimes);
        Assert.Equal(SimulationTime.Zero, route.Duration);
    }

    [Fact]
    public void A_route_between_unknown_nodes_does_not_exist()
    {
        Assert.Null(_airfield.ShortestTaxiRoute(Node(1), Node(99)));
        Assert.Null(_airfield.ShortestTaxiRoute(Node(99), Node(1)));
    }

    [Fact]
    public void A_vehicle_at_the_start_is_at_the_beginning_of_the_first_leg()
    {
        var point = RouteBetween(1, 4).PointAt(SimulationTime.Zero);

        Assert.Equal(new RoutePoint(Node(1), Node(2), 0), point);
    }

    [Fact]
    public void A_vehicle_part_way_along_a_leg_is_that_fraction_along_it()
    {
        var route = RouteBetween(1, 4);

        Assert.Equal(new RoutePoint(Node(1), Node(2), 0.5), route.PointAt(Seconds(15)));
        Assert.Equal(new RoutePoint(Node(2), Node(4), 0.5), route.PointAt(Seconds(42.5)));
    }

    [Fact]
    public void A_vehicle_at_a_junction_is_at_the_start_of_the_next_leg()
    {
        Assert.Equal(new RoutePoint(Node(2), Node(4), 0), RouteBetween(1, 4).PointAt(Seconds(30)));
    }

    [Fact]
    public void A_vehicle_at_the_end_is_at_the_end_of_the_last_leg()
    {
        var route = RouteBetween(1, 4);

        Assert.Equal(new RoutePoint(Node(2), Node(4), 1), route.PointAt(Seconds(55)));
    }

    [Fact]
    public void Times_outside_the_route_are_clamped_to_its_ends()
    {
        var route = RouteBetween(1, 4);

        Assert.Equal(route.PointAt(SimulationTime.Zero), route.PointAt(Seconds(-10)));
        Assert.Equal(route.PointAt(Seconds(55)), route.PointAt(Seconds(500)));
    }

    [Fact]
    public void A_route_to_the_same_node_always_sits_on_that_node()
    {
        Assert.Equal(new RoutePoint(Node(2), Node(2), 0), RouteBetween(2, 2).PointAt(Seconds(5)));
    }
}
