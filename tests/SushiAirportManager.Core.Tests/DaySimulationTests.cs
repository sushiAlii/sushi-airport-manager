using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DaySimulationTests
{
    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime At(int hour, int minute) => Seconds((hour * 3_600) + (minute * 60));

    private static Flight Visit(
        int id,
        AircraftSizeClass size,
        int gate,
        SimulationTime arrival,
        SimulationTime departure) =>
        new(new FlightId(id), new AirlineId(1), size, new GateId(gate), arrival, departure);

    private static DaySimulation CalmDay(params Flight[] flights) =>
        new(Schedule.Create(flights, SampleAirfields.Prototype()).Value, DayRules.Calm, seed: 1);

    private static FlightOutcome OutcomeOf(DaySimulation day, int flight) =>
        day.Outcomes.Single(outcome => outcome.Flight == new FlightId(flight));

    [Fact]
    public void A_lone_flight_lands_early_enough_to_be_in_block_on_schedule()
    {
        var day = CalmDay(Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(FlightStatus.Departed, outcome.Status);
        Assert.Equal(Seconds(21_490), outcome.Landing);
        Assert.Equal(At(6, 0), outcome.InBlock);
        Assert.Equal(At(7, 0), outcome.OffBlock);
        Assert.Equal(Seconds(25_255), outcome.Takeoff);
    }

    [Fact]
    public void A_flight_on_time_in_every_step_carries_no_delay()
    {
        var day = CalmDay(Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(SimulationTime.Zero, outcome.ArrivalDelay);
        Assert.Equal(SimulationTime.Zero, outcome.DepartureDelay);
        Assert.Empty(outcome.Delays);
        Assert.Equal(outcome.PlannedGate, outcome.ActualGate);
    }

    [Fact]
    public void Status_follows_the_flight_through_its_visit()
    {
        var day = CalmDay(Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0)));

        var statuses = new List<FlightStatus>();

        foreach (var checkpoint in new[] { 21_000, 21_495, 21_700, 25_210, 25_300 })
        {
            day.RunUntil(Seconds(checkpoint));
            statuses.Add(OutcomeOf(day, 1).Status);
        }

        Assert.Equal(
            [FlightStatus.Scheduled, FlightStatus.Inbound, FlightStatus.AtGate, FlightStatus.Outbound, FlightStatus.Departed],
            statuses);
    }

    [Fact]
    public void Times_appear_in_the_outcome_only_once_they_have_happened()
    {
        var day = CalmDay(Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0)));

        day.RunUntil(Seconds(21_700));

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(Seconds(21_490), outcome.Landing);
        Assert.Equal(At(6, 0), outcome.InBlock);
        Assert.Null(outcome.OffBlock);
        Assert.Null(outcome.Takeoff);
    }

    [Fact]
    public void The_calm_prototype_day_runs_every_flight_to_departure_without_delay()
    {
        var schedule = SampleSchedules.Prototype();
        var day = new DaySimulation(schedule, DayRules.Calm, seed: 1);

        day.RunToEnd();

        Assert.Equal(9, day.Outcomes.Count);
        Assert.All(day.Outcomes, outcome => Assert.Equal(FlightStatus.Departed, outcome.Status));
        Assert.All(day.Outcomes, outcome => Assert.Equal(SimulationTime.Zero, outcome.DepartureDelay));
    }

    [Fact]
    public void Two_flights_leaving_together_queue_for_the_runway()
    {
        var day = CalmDay(
            Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(8, 0)),
            Visit(2, AircraftSizeClass.Medium, 2, At(6, 20), At(8, 0)));

        day.RunToEnd();

        Assert.Equal(Seconds(28_855), OutcomeOf(day, 1).Takeoff);
        Assert.Equal(Seconds(28_915), OutcomeOf(day, 2).Takeoff);
        Assert.Equal([new DelaySegment(DelayCause.RunwayQueue, Seconds(60))], OutcomeOf(day, 2).Delays);
        Assert.Empty(OutcomeOf(day, 1).Delays);
    }

    [Fact]
    public void A_flight_scheduled_before_it_could_have_landed_arrives_late_instead_of_failing()
    {
        var day = CalmDay(Visit(1, AircraftSizeClass.Medium, 1, Seconds(60), At(1, 0)));

        day.RunToEnd();

        var outcome = OutcomeOf(day, 1);
        Assert.Equal(FlightStatus.Departed, outcome.Status);
        Assert.Equal(SimulationTime.Zero, outcome.Landing);
        Assert.Equal(Seconds(50), outcome.ArrivalDelay);
    }

    [Fact]
    public void Outcomes_are_listed_in_flight_order()
    {
        var day = CalmDay(
            Visit(7, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0)),
            Visit(3, AircraftSizeClass.Medium, 2, At(6, 20), At(7, 30)));

        Assert.Equal([3, 7], day.Outcomes.Select(outcome => outcome.Flight.Value));
    }
}
