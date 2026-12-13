using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class RunwaySimulationTests
{
    private static readonly SimulationTime _endOfDay = SimulationTime.FromSeconds(86_400);

    private readonly List<RunwayMovement> _announced = [];

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static MovementRequest Departure(int flight, AircraftSizeClass size, double requestedAtSeconds) =>
        new(new FlightId(flight), MovementKind.Departure, size, Seconds(requestedAtSeconds));

    private static MovementRequest Arrival(int flight, AircraftSizeClass size, double requestedAtSeconds) =>
        new(new FlightId(flight), MovementKind.Arrival, size, Seconds(requestedAtSeconds));

    private RunwaySimulation SingleRunway() =>
        new(SampleAirfields.Prototype(), RunwayTimings.Default, _announced.Add);

    private static IReadOnlyList<RunwayMovement> RunDay(RunwaySimulation simulation, params MovementRequest[] requests)
    {
        foreach (var request in requests)
        {
            simulation.Request(request);
        }

        simulation.RunUntil(_endOfDay);
        return simulation.Movements;
    }

    [Fact]
    public void A_lone_request_starts_when_it_asks()
    {
        var movements = RunDay(SingleRunway(), Departure(1, AircraftSizeClass.Medium, 100));

        var movement = Assert.Single(movements);
        Assert.Equal(Seconds(100), movement.Start);
        Assert.Equal(Seconds(145), movement.Vacated);
        Assert.Equal(SimulationTime.Zero, movement.Delay);
    }

    [Fact]
    public void Nothing_is_assigned_before_the_request_is_due()
    {
        var simulation = SingleRunway();
        simulation.Request(Departure(1, AircraftSizeClass.Medium, 500));

        simulation.RunUntil(Seconds(100));

        Assert.Empty(simulation.Movements);
    }

    [Fact]
    public void A_following_light_aircraft_waits_120_seconds_behind_a_heavy_one()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Heavy, 0),
            Departure(2, AircraftSizeClass.Light, 0));

        Assert.Equal([Seconds(0), Seconds(120)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void Two_medium_departures_are_60_seconds_apart()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 0));

        Assert.Equal([Seconds(0), Seconds(60)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void Occupancy_sets_the_gap_when_it_exceeds_the_wake_separation()
    {
        var movements = RunDay(
            SingleRunway(),
            Arrival(1, AircraftSizeClass.Heavy, 0),
            Departure(2, AircraftSizeClass.Heavy, 0));

        Assert.Equal([Seconds(0), Seconds(65)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void Back_to_back_arrivals_keep_the_approach_spacing()
    {
        var movements = RunDay(
            SingleRunway(),
            Arrival(1, AircraftSizeClass.Medium, 0),
            Arrival(2, AircraftSizeClass.Medium, 0));

        Assert.Equal([Seconds(0), Seconds(90)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void Delay_is_the_time_spent_waiting_for_the_runway()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Heavy, 0),
            Departure(2, AircraftSizeClass.Light, 30));

        Assert.Equal(Seconds(90), movements[1].Delay);
    }

    [Fact]
    public void A_movement_requested_after_the_runway_is_clear_starts_at_once()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 1_000));

        Assert.Equal(Seconds(1_000), movements[1].Start);
    }

    [Fact]
    public void Every_assignment_is_announced_in_order()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 0));

        Assert.Equal(movements, _announced);
    }

    [Fact]
    public void A_request_in_the_past_is_rejected()
    {
        var simulation = SingleRunway();
        simulation.RunUntil(Seconds(100));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            simulation.Request(Departure(1, AircraftSizeClass.Medium, 50)));
    }
}
