using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class MovementRequestsTests
{
    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static Schedule ScheduleOf(params Flight[] flights) =>
        Schedule.Create(flights, SampleAirfields.Prototype()).Value;

    private static Flight HeavyVisit(int id, double arrivalSeconds, double departureSeconds) =>
        new(
            new FlightId(id),
            new AirlineId(1),
            AircraftSizeClass.Heavy,
            new GateId(3),
            Seconds(arrivalSeconds),
            Seconds(departureSeconds));

    [Fact]
    public void A_flight_asks_for_an_arrival_when_it_lands_and_a_departure_when_it_leaves()
    {
        var requests = MovementRequests.For(ScheduleOf(HeavyVisit(7, 3_600, 9_000)));

        Assert.Equal(
            [
                new MovementRequest(new FlightId(7), MovementKind.Arrival, AircraftSizeClass.Heavy, Seconds(3_600)),
                new MovementRequest(new FlightId(7), MovementKind.Departure, AircraftSizeClass.Heavy, Seconds(9_000)),
            ],
            requests);
    }

    [Fact]
    public void Every_flight_in_the_prototype_schedule_asks_for_two_movements()
    {
        var requests = MovementRequests.For(SampleSchedules.Prototype());

        Assert.Equal(18, requests.Count);
    }

    [Fact]
    public void Requests_come_in_time_order()
    {
        var requests = MovementRequests.For(SampleSchedules.Prototype());

        Assert.Equal(requests.Select(request => request.RequestedAt).Order(), requests.Select(request => request.RequestedAt));
    }

    [Fact]
    public void The_prototype_schedule_runs_to_eighteen_runway_movements()
    {
        var schedule = SampleSchedules.Prototype();
        var simulation = new RunwaySimulation(schedule.Airfield, RunwayTimings.Default, _ => { });

        foreach (var request in MovementRequests.For(schedule))
        {
            simulation.Request(request);
        }

        simulation.RunUntil(SimulationTime.FromSeconds(86_400));

        Assert.Equal(18, simulation.Movements.Count);
        Assert.All(simulation.Movements, movement => Assert.True(movement.Start >= movement.Request.RequestedAt));
    }
}
