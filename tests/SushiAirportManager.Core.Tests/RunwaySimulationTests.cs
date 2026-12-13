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

    private RunwaySimulation TwoRunways() =>
        new(TestAirfields.TwoRunways(), RunwayTimings.Default, _announced.Add);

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
    public void A_waiting_arrival_goes_before_a_waiting_departure_that_asked_earlier()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 10),
            Arrival(3, AircraftSizeClass.Medium, 20));

        Assert.Equal([1, 3, 2], movements.Select(movement => movement.Request.Flight.Value));
        Assert.Equal([Seconds(0), Seconds(60), Seconds(120)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void An_arrival_asking_during_a_wake_wait_still_goes_before_the_waiting_departure()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Heavy, 0),
            Departure(2, AircraftSizeClass.Light, 10),
            Arrival(3, AircraftSizeClass.Medium, 60));

        Assert.Equal([1, 3, 2], movements.Select(movement => movement.Request.Flight.Value));
        Assert.Equal([Seconds(0), Seconds(120), Seconds(240)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void A_movement_is_announced_only_once_its_start_time_is_reached()
    {
        var simulation = SingleRunway();
        simulation.Request(Departure(1, AircraftSizeClass.Heavy, 0));
        simulation.Request(Departure(2, AircraftSizeClass.Light, 0));

        simulation.RunUntil(Seconds(60));

        Assert.Equal([Seconds(0)], _announced.Select(movement => movement.Start));
    }

    [Fact]
    public void Waiting_movements_of_the_same_kind_go_in_the_order_they_asked()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(5, AircraftSizeClass.Medium, 10),
            Departure(4, AircraftSizeClass.Medium, 20));

        Assert.Equal([1, 5, 4], movements.Select(movement => movement.Request.Flight.Value));
    }

    [Fact]
    public void Requests_at_the_same_instant_put_arrivals_first_whatever_the_submission_order()
    {
        var movements = RunDay(
            SingleRunway(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Arrival(2, AircraftSizeClass.Medium, 0));

        Assert.Equal([2, 1], movements.Select(movement => movement.Request.Flight.Value));
    }

    [Fact]
    public void A_departure_still_goes_once_the_arrivals_have_cleared()
    {
        var movements = RunDay(
            SingleRunway(),
            Arrival(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 0));

        Assert.Equal([Seconds(0), Seconds(60)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void Two_runways_take_simultaneous_requests_in_parallel()
    {
        var movements = RunDay(
            TwoRunways(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 0));

        Assert.Equal([Seconds(0), Seconds(0)], movements.Select(movement => movement.Start));
        Assert.Equal([new RunwayId(1), new RunwayId(2)], movements.Select(movement => movement.Runway));
    }

    [Fact]
    public void A_third_simultaneous_request_waits_for_the_first_runway_to_free_up()
    {
        var movements = RunDay(
            TwoRunways(),
            Departure(1, AircraftSizeClass.Medium, 0),
            Departure(2, AircraftSizeClass.Medium, 0),
            Departure(3, AircraftSizeClass.Medium, 0));

        Assert.Equal([Seconds(0), Seconds(0), Seconds(60)], movements.Select(movement => movement.Start));
    }

    [Fact]
    public void A_lone_request_takes_the_lowest_numbered_runway()
    {
        var movements = RunDay(TwoRunways(), Departure(1, AircraftSizeClass.Medium, 0));

        Assert.Equal(new RunwayId(1), Assert.Single(movements).Runway);
    }

    [Fact]
    public void A_request_goes_to_the_runway_where_it_can_start_sooner()
    {
        var movements = RunDay(
            TwoRunways(),
            Departure(1, AircraftSizeClass.Heavy, 0),
            Departure(2, AircraftSizeClass.Light, 0),
            Departure(3, AircraftSizeClass.Light, 100));

        Assert.Equal(new RunwayId(2), movements[2].Runway);
        Assert.Equal(Seconds(100), movements[2].Start);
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
