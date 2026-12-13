using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class OutcomeTimesTests
{
    private static readonly GateId _gate1 = new(1);
    private static readonly GateId _gate3 = new(3);
    private static readonly GateId _gate4 = new(4);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime Minutes(double minutes) => Seconds(minutes * 60);

    private static SimulationTime At(int hour, int minute) => Minutes((hour * 60) + minute);

    private static Flight Visit(int id, AircraftSizeClass size, GateId gate, SimulationTime arrival, SimulationTime departure) =>
        new(new FlightId(id), new AirlineId(1), size, gate, arrival, departure);

    private static Func<Flight, FlightLuck> LateBy(params (int Flight, double Minutes)[] lateness) =>
        flight => new FlightLuck(
            Minutes(lateness.Where(entry => entry.Flight == flight.Id.Value).Select(entry => entry.Minutes).FirstOrDefault()),
            Turnaround.MinimumFor(flight.Size));

    private static DaySimulation Day(Func<Flight, FlightLuck> luckOf, params Flight[] flights)
    {
        var day = new DaySimulation(Schedule.Create(flights, SampleAirfields.Prototype()).Value, DayRules.Calm, luckOf);
        day.RunToEnd();
        return day;
    }

    private static FlightOutcome OutcomeOf(DaySimulation day, int flight) =>
        day.Outcomes.Single(outcome => outcome.Flight == new FlightId(flight));

    [Fact]
    public void A_flight_that_departs_has_every_milestone_in_order()
    {
        var day = Day(LateBy(), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        var outcome = OutcomeOf(day, 1);

        Assert.True(outcome.ArrivalRequested <= outcome.Landing);
        Assert.True(outcome.Landing <= outcome.StandReached);
        Assert.True(outcome.StandReached <= outcome.GateAssigned);
        Assert.True(outcome.GateAssigned <= outcome.InBlock);
        Assert.True(outcome.InBlock <= outcome.OffBlock);
        Assert.True(outcome.OffBlock <= outcome.DepartureRequested);
        Assert.True(outcome.DepartureRequested <= outcome.Takeoff);
        Assert.Null(outcome.DivertedAt);
    }

    [Fact]
    public void The_stand_is_reached_after_the_landing_roll_and_the_taxi_in()
    {
        var day = Day(LateBy(), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        var outcome = OutcomeOf(day, 1);

        Assert.Equal(outcome.Landing!.Value.Plus(Seconds(55 + 55)), outcome.StandReached);
    }

    [Fact]
    public void A_flight_that_finds_its_gate_free_is_assigned_it_the_moment_it_reaches_the_stand()
    {
        var day = Day(LateBy(), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        var outcome = OutcomeOf(day, 1);

        Assert.Equal(outcome.StandReached, outcome.GateAssigned);
        Assert.Equal(outcome.GateAssigned, outcome.InBlock);
    }

    [Fact]
    public void The_departure_is_requested_after_the_taxi_out()
    {
        var day = Day(LateBy(), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        var outcome = OutcomeOf(day, 1);

        Assert.Equal(outcome.OffBlock!.Value.Plus(Seconds(55)), outcome.DepartureRequested);
    }

    [Fact]
    public void A_held_flight_is_assigned_its_gate_after_its_gate_wait()
    {
        var day = Day(
            LateBy((1, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Super, _gate4, At(7, 5), At(10, 0)));

        var held = OutcomeOf(day, 2);

        Assert.Equal(Minutes(25), held.GateAssigned!.Value.Minus(held.StandReached!.Value));
        Assert.Equal(held.GateAssigned, held.InBlock);
    }

    [Fact]
    public void A_flight_given_another_gate_taxis_there_after_it_is_assigned()
    {
        var day = Day(
            LateBy((1, 30), (2, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate3, At(6, 0), At(7, 0)),
            Visit(3, AircraftSizeClass.Heavy, _gate3, At(7, 10), At(11, 0)));

        var reassigned = OutcomeOf(day, 3);

        Assert.Equal(At(7, 20), reassigned.GateAssigned);
        Assert.Equal(reassigned.GateAssigned!.Value.Plus(Seconds(50)), reassigned.InBlock);
    }

    [Fact]
    public void A_diverted_flight_has_a_diversion_time_and_no_later_milestone()
    {
        var airfield = TestAirfields.ManyGates(25);
        var flights = Enumerable.Range(1, 25).Select(number => new Flight(
            new FlightId(number),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(number),
            Minutes(6 * 60),
            Minutes(7 * 60)));
        var day = new DaySimulation(Schedule.Create(flights, airfield).Value, DayRules.Calm, seed: 1);
        day.RunToEnd();

        var diverted = day.Outcomes.Where(outcome => outcome.Status == FlightStatus.Diverted).ToList();

        Assert.NotEmpty(diverted);
        Assert.All(diverted, outcome => Assert.Equal(outcome.ArrivalRequested.Plus(DayRules.Calm.MaxHolding), outcome.DivertedAt));
        Assert.All(diverted, outcome => Assert.Null(outcome.StandReached));
        Assert.All(diverted, outcome => Assert.Null(outcome.GateAssigned));
        Assert.All(diverted, outcome => Assert.Null(outcome.DepartureRequested));
    }
}
