using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class RunwayWithdrawTests
{
    private static readonly SimulationTime _endOfDay = SimulationTime.FromSeconds(86_400);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static MovementRequest Departure(int flight, AircraftSizeClass size, double requestedAtSeconds) =>
        new(new FlightId(flight), MovementKind.Departure, size, Seconds(requestedAtSeconds));

    private static RunwaySimulation SingleRunway() =>
        new(SampleAirfields.Prototype(), RunwayTimings.Default, _ => { });

    [Fact]
    public void A_withdrawn_waiting_request_is_never_assigned()
    {
        var simulation = SingleRunway();
        simulation.Request(Departure(1, AircraftSizeClass.Heavy, 0));
        simulation.Request(Departure(2, AircraftSizeClass.Light, 10));
        simulation.RunUntil(Seconds(30));

        var withdrawn = simulation.Withdraw(new FlightId(2), MovementKind.Departure, Seconds(30));
        simulation.RunUntil(_endOfDay);

        Assert.True(withdrawn);
        Assert.Equal([1], simulation.Movements.Select(movement => movement.Request.Flight.Value));
    }

    [Fact]
    public void The_next_request_takes_the_freed_slot_at_once()
    {
        var simulation = SingleRunway();
        simulation.Request(Departure(1, AircraftSizeClass.Heavy, 0));
        simulation.Request(Departure(2, AircraftSizeClass.Light, 10));
        simulation.Request(Departure(3, AircraftSizeClass.Heavy, 20));
        simulation.RunUntil(Seconds(30));

        simulation.Withdraw(new FlightId(2), MovementKind.Departure, Seconds(30));
        simulation.RunUntil(_endOfDay);

        Assert.Equal([Seconds(0), Seconds(60)], simulation.Movements.Select(movement => movement.Start));
    }

    [Fact]
    public void A_movement_that_has_started_cannot_be_withdrawn()
    {
        var simulation = SingleRunway();
        simulation.Request(Departure(1, AircraftSizeClass.Medium, 0));
        simulation.RunUntil(Seconds(10));

        var withdrawn = simulation.Withdraw(new FlightId(1), MovementKind.Departure, Seconds(10));

        Assert.False(withdrawn);
        Assert.Single(simulation.Movements);
    }

    [Fact]
    public void A_request_that_was_never_made_cannot_be_withdrawn()
    {
        var simulation = SingleRunway();

        var withdrawn = simulation.Withdraw(new FlightId(1), MovementKind.Arrival, Seconds(0));

        Assert.False(withdrawn);
    }

    [Fact]
    public void Runway_events_and_other_events_run_in_a_single_timeline()
    {
        RunwaySimulation? runway = null;
        var movementsSeenAtFiveSeconds = -1;
        var scheduler = new EventScheduler((simulationEvent, at) =>
        {
            if (simulationEvent is Probe)
            {
                movementsSeenAtFiveSeconds = runway!.Movements.Count;
            }
            else
            {
                runway!.Handle(simulationEvent, at);
            }
        });
        runway = new RunwaySimulation(SampleAirfields.Prototype(), RunwayTimings.Default, _ => { }, scheduler);
        runway.Request(Departure(1, AircraftSizeClass.Medium, 0));
        scheduler.Schedule(Seconds(5), new Probe());

        scheduler.RunDueEvents(_endOfDay);

        Assert.Equal(1, movementsSeenAtFiveSeconds);
    }

    private sealed record Probe : SimulationEvent;
}
