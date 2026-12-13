using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FlightApproachTests
{
    private static readonly SimulationTime _approach = SimulationTime.FromSeconds(21_490);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static DaySimulation LoneFlight()
    {
        var flight = new Flight(
            new FlightId(1),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(1),
            Seconds(6 * 3_600),
            Seconds(7 * 3_600));

        return new DaySimulation(Schedule.Create([flight], SampleAirfields.Prototype()).Value, DayRules.Calm, seed: 1);
    }

    private static FlightOutcome Only(DaySimulation day) => day.Outcomes.Single();

    [Fact]
    public void A_flight_is_scheduled_until_its_approach_begins()
    {
        var day = LoneFlight();

        day.RunUntil(Seconds(0));

        Assert.Equal(FlightStatus.Scheduled, Only(day).Status);
    }

    [Fact]
    public void A_flight_is_still_scheduled_one_millisecond_before_its_approach()
    {
        var day = LoneFlight();

        day.RunUntil(_approach.Minus(new SimulationTime(1)));

        Assert.Equal(FlightStatus.Scheduled, Only(day).Status);
    }

    [Fact]
    public void A_flight_is_inbound_the_moment_its_approach_begins()
    {
        var day = LoneFlight();

        day.RunUntil(_approach);

        Assert.Equal(FlightStatus.Inbound, Only(day).Status);
    }

    [Fact]
    public void A_scheduled_flight_already_knows_when_it_will_ask_for_the_runway()
    {
        var day = LoneFlight();

        day.RunUntil(Seconds(0));

        Assert.Equal(_approach, Only(day).ArrivalRequested);
    }

    [Fact]
    public void A_scheduled_flight_has_no_runway_movement_yet()
    {
        var day = LoneFlight();

        day.RunUntil(_approach.Minus(new SimulationTime(1)));

        Assert.Empty(day.RunwayMovements);
    }

    [Fact]
    public void The_whole_visit_still_completes_after_a_scheduled_start()
    {
        var day = LoneFlight();

        day.RunToEnd();

        Assert.Equal(FlightStatus.Departed, Only(day).Status);
    }
}
