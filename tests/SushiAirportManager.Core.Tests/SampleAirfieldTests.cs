using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class SampleAirfieldTests
{
    [Fact]
    public void The_prototype_airfield_has_one_runway_and_four_gates()
    {
        var airfield = SampleAirfields.Prototype();

        Assert.Single(airfield.Runways);
        Assert.Equal(4, airfield.Gates.Count);
    }

    [Fact]
    public void The_prototype_gates_grow_in_size_with_distance_from_the_runway()
    {
        var airfield = SampleAirfields.Prototype();

        var sizes = airfield.Gates.Select(gate => gate.MaxSize);

        Assert.Equal(
            [AircraftSizeClass.Medium, AircraftSizeClass.Medium, AircraftSizeClass.Heavy, AircraftSizeClass.Super],
            sizes);
    }

    [Fact]
    public void Every_gate_of_the_prototype_airfield_can_reach_the_runway()
    {
        var airfield = SampleAirfields.Prototype();
        var runway = airfield.Runways.Single();

        var taxiTimes = airfield.Gates.Select(gate => airfield.ShortestTaxiTime(runway.ThresholdNode, gate.StandNode));

        Assert.All(taxiTimes, taxiTime => Assert.NotNull(taxiTime));
    }

    [Fact]
    public void Gates_further_from_the_runway_take_longer_to_reach()
    {
        var airfield = SampleAirfields.Prototype();
        var runway = airfield.Runways.Single();

        var nearest = airfield.ShortestTaxiTime(runway.ThresholdNode, airfield.Gates[0].StandNode);
        var furthest = airfield.ShortestTaxiTime(runway.ThresholdNode, airfield.Gates[^1].StandNode);

        Assert.Equal(SimulationTime.FromSeconds(55), nearest);
        Assert.Equal(SimulationTime.FromSeconds(75), furthest);
    }
}
