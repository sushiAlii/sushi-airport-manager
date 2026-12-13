using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class RunwayTimingsTests
{
    private static readonly AircraftSizeClass[] _allClasses = Enum.GetValues<AircraftSizeClass>();

    [Theory]
    [InlineData(MovementKind.Arrival)]
    [InlineData(MovementKind.Departure)]
    public void Occupancy_grows_with_aircraft_size(MovementKind kind)
    {
        var occupancies = _allClasses.Select(size => RunwayTimings.Default.OccupancyFor(kind, size)).ToList();

        Assert.Equal(occupancies.Order().ToList(), occupancies);
        Assert.Equal(occupancies.Count, occupancies.Distinct().Count());
    }

    [Theory]
    [InlineData(AircraftSizeClass.Light)]
    [InlineData(AircraftSizeClass.Medium)]
    [InlineData(AircraftSizeClass.Heavy)]
    [InlineData(AircraftSizeClass.Super)]
    public void Departures_occupy_the_runway_for_less_time_than_arrivals(AircraftSizeClass size) =>
        Assert.True(
            RunwayTimings.Default.OccupancyFor(MovementKind.Departure, size)
            < RunwayTimings.Default.OccupancyFor(MovementKind.Arrival, size));

    [Fact]
    public void A_medium_arrival_occupies_the_runway_for_55_seconds() =>
        Assert.Equal(
            SimulationTime.FromSeconds(55),
            RunwayTimings.Default.OccupancyFor(MovementKind.Arrival, AircraftSizeClass.Medium));

    [Fact]
    public void A_medium_departure_occupies_the_runway_for_45_seconds() =>
        Assert.Equal(
            SimulationTime.FromSeconds(45),
            RunwayTimings.Default.OccupancyFor(MovementKind.Departure, AircraftSizeClass.Medium));

    [Fact]
    public void Approach_spacing_is_90_seconds() =>
        Assert.Equal(SimulationTime.FromSeconds(90), RunwayTimings.Default.ApproachSpacing);

    [Fact]
    public void An_undefined_size_class_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RunwayTimings.Default.OccupancyFor(MovementKind.Arrival, (AircraftSizeClass)99));
}
