using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class KnockOnDelayTests
{
    private static readonly GateId _gate1 = new(1);
    private static readonly GateId _gate2 = new(2);
    private static readonly GateId _gate3 = new(3);
    private static readonly GateId _gate4 = new(4);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime Minutes(double minutes) => Seconds(minutes * 60);

    private static SimulationTime At(int hour, int minute) => Minutes((hour * 60) + minute);

    private static Flight Visit(
        int id,
        AircraftSizeClass size,
        GateId gate,
        SimulationTime arrival,
        SimulationTime departure) =>
        new(new FlightId(id), new AirlineId(1), size, gate, arrival, departure);

    private static Func<Flight, FlightLuck> LateBy(params (int Flight, double Minutes)[] lateness) =>
        flight => new FlightLuck(
            Minutes(lateness.Where(entry => entry.Flight == flight.Id.Value).Select(entry => entry.Minutes).FirstOrDefault()),
            Turnaround.MinimumFor(flight.Size));

    private static DaySimulation Day(Func<Flight, FlightLuck> luckOf, params Flight[] flights) =>
        new(Schedule.Create(flights, SampleAirfields.Prototype()).Value, DayRules.Calm, luckOf);

    private static FlightOutcome OutcomeOf(DaySimulation day, int flight) =>
        day.Outcomes.Single(outcome => outcome.Flight == new FlightId(flight));

    [Fact]
    public void A_late_inbound_with_no_slack_passes_its_delay_on_as_reactionary_delay()
    {
        var day = Day(LateBy((1, 20)), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(6, 45)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(At(6, 20), outcome.InBlock);
        Assert.Equal(At(7, 5), outcome.OffBlock);
        Assert.Equal(Minutes(20), outcome.DepartureDelay);
        Assert.Equal(
            [new DelaySegment(DelayCause.InboundLate, Minutes(20)), new DelaySegment(DelayCause.Reactionary, Minutes(20))],
            outcome.Delays);
    }

    [Fact]
    public void Slack_in_the_schedule_absorbs_a_late_inbound()
    {
        var day = Day(LateBy((1, 10)), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(At(7, 0), outcome.OffBlock);
        Assert.Equal(SimulationTime.Zero, outcome.DepartureDelay);
        Assert.Equal([new DelaySegment(DelayCause.InboundLate, Minutes(10))], outcome.Delays);
    }

    [Fact]
    public void Lateness_beyond_the_slack_delays_the_departure_by_the_remainder()
    {
        var day = Day(LateBy((1, 30)), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(At(7, 15), outcome.OffBlock);
        Assert.Equal(
            [new DelaySegment(DelayCause.InboundLate, Minutes(30)), new DelaySegment(DelayCause.Reactionary, Minutes(15))],
            outcome.Delays);
    }

    [Fact]
    public void A_turnaround_overrun_is_counted_apart_from_reactionary_delay()
    {
        var schedule = Schedule.Create(
            [Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0))],
            SampleAirfields.Prototype()).Value;
        var day = new DaySimulation(schedule, DayRules.Calm, _ => new FlightLuck(SimulationTime.Zero, Minutes(75)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(At(7, 15), outcome.OffBlock);
        Assert.Equal([new DelaySegment(DelayCause.TurnaroundOverrun, Minutes(15))], outcome.Delays);
    }

    [Fact]
    public void An_aircraft_finding_its_gate_busy_takes_the_smallest_free_gate_that_fits()
    {
        var day = Day(
            LateBy((1, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate1, At(7, 5), At(8, 0)));

        day.RunToEnd();

        var displaced = OutcomeOf(day, 2);
        Assert.Equal(_gate1, displaced.PlannedGate);
        Assert.Equal(_gate2, displaced.ActualGate);
        Assert.Equal(At(7, 5).Plus(Seconds(50)), displaced.InBlock);
        Assert.Equal(Seconds(50), displaced.ArrivalDelay);
    }

    [Fact]
    public void When_the_next_gate_is_busy_too_a_larger_gate_is_used()
    {
        var day = Day(
            LateBy((1, 40), (3, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)),
            Visit(3, AircraftSizeClass.Medium, _gate2, At(6, 20), At(7, 20)),
            Visit(2, AircraftSizeClass.Medium, _gate1, At(7, 5), At(8, 0)));

        day.RunToEnd();

        var displaced = OutcomeOf(day, 2);
        Assert.Equal(_gate3, displaced.ActualGate);
        Assert.Equal(At(7, 5).Plus(Seconds(70)), displaced.InBlock);
    }

    [Fact]
    public void A_reassignment_can_cascade_to_the_next_flight_planned_for_that_gate()
    {
        var day = Day(
            LateBy((1, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate1, At(7, 5), At(8, 0)),
            Visit(4, AircraftSizeClass.Medium, _gate2, At(7, 20), At(8, 30)));

        day.RunToEnd();

        var cascaded = OutcomeOf(day, 4);
        Assert.Equal(_gate2, cascaded.PlannedGate);
        Assert.Equal(_gate3, cascaded.ActualGate);
        Assert.Equal(At(7, 20).Plus(Seconds(70)), cascaded.InBlock);
    }

    [Fact]
    public void With_no_fitting_gate_free_the_aircraft_holds_until_its_own_gate_clears()
    {
        var day = Day(
            LateBy((1, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Super, _gate4, At(7, 5), At(10, 0)));

        day.RunUntil(At(7, 10));
        var statusWhileWaiting = OutcomeOf(day, 2).Status;
        day.RunToEnd();

        var held = OutcomeOf(day, 2);
        Assert.Equal(FlightStatus.HoldingForGate, statusWhileWaiting);
        Assert.Equal(_gate4, held.ActualGate);
        Assert.Equal(At(7, 30), held.InBlock);
        Assert.Equal([new DelaySegment(DelayCause.GateWait, Minutes(25))], held.Delays);
        Assert.Equal(Minutes(25), held.ArrivalDelay);
    }

    [Fact]
    public void A_held_aircraft_given_another_gate_is_no_longer_holding_while_it_taxis()
    {
        var day = Day(
            LateBy((1, 30), (2, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate3, At(6, 0), At(7, 0)),
            Visit(3, AircraftSizeClass.Heavy, _gate3, At(7, 10), At(11, 0)));

        day.RunUntil(At(7, 15));
        var whileWaiting = OutcomeOf(day, 3).Status;
        day.RunUntil(At(7, 20).Plus(Seconds(30)));
        var whileTaxiing = OutcomeOf(day, 3).Status;
        day.RunUntil(At(7, 21));
        var atGate = OutcomeOf(day, 3).Status;

        Assert.Equal(FlightStatus.HoldingForGate, whileWaiting);
        Assert.Equal(FlightStatus.Inbound, whileTaxiing);
        Assert.Equal(FlightStatus.AtGate, atGate);
        Assert.Equal(_gate4, OutcomeOf(day, 3).ActualGate);
        Assert.Equal(At(7, 20).Plus(Seconds(50)), OutcomeOf(day, 3).InBlock);
    }

    [Fact]
    public void A_gate_freed_on_schedule_is_free_for_the_next_flight_planned_there()
    {
        var day = Day(
            LateBy(),
            Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate1, At(7, 5), At(8, 0)));

        day.RunToEnd();

        Assert.Equal(_gate1, OutcomeOf(day, 2).ActualGate);
        Assert.Equal(At(7, 5), OutcomeOf(day, 2).InBlock);
    }
}
