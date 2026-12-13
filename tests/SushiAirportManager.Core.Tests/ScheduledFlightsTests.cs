using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ScheduledFlightsTests
{
    private static readonly Flight _first = Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0));
    private static readonly Flight _second = Visit(2, AircraftSizeClass.Medium, 2, At(6, 1), At(7, 5));
    private static readonly Flight _third = Visit(3, AircraftSizeClass.Heavy, 3, At(8, 0), At(9, 45));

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

    private static List<string> Described(DaySimulation day) => [.. day.Outcomes.Select(TestOutcomes.Describe)];

    private static FlightOutcome OutcomeOf(DaySimulation day, int flight) =>
        day.Outcomes.Single(outcome => outcome.Flight == new FlightId(flight));

    [Fact]
    public void A_new_simulation_has_run_to_time_zero()
    {
        Assert.Equal(SimulationTime.Zero, CalmDay(_first).Now);
    }

    [Fact]
    public void Now_follows_the_time_the_simulation_was_run_until()
    {
        var day = CalmDay(_first);

        day.RunUntil(Seconds(100));

        Assert.Equal(Seconds(100), day.Now);
    }

    [Fact]
    public void Now_never_goes_backwards()
    {
        var day = CalmDay(_first);

        day.RunUntil(Seconds(500));
        day.RunUntil(Seconds(100));

        Assert.Equal(Seconds(500), day.Now);
    }

    [Fact]
    public void The_approach_time_is_when_the_flight_will_ask_for_the_runway()
    {
        var day = CalmDay(_second);

        Assert.Equal(OutcomeOf(day, 2).ArrivalRequested, day.ApproachTimeOf(_second));
    }

    [Fact]
    public void A_flight_added_before_time_passes_flies_as_if_it_had_always_been_there()
    {
        var always = CalmDay(_first, _second, _third);
        var added = CalmDay(_first, _third);

        added.Add(_second);
        always.RunToEnd();
        added.RunToEnd();

        Assert.Equal(Described(always), Described(added));
        Assert.Equal(always.RunwayMovements, added.RunwayMovements);
    }

    [Fact]
    public void A_flight_added_while_the_day_runs_flies_normally()
    {
        var always = CalmDay(_first, _second, _third);
        var added = CalmDay(_first, _third);

        added.RunUntil(Seconds(10_000));
        added.Add(_second);
        always.RunToEnd();
        added.RunToEnd();

        Assert.Equal(Described(always), Described(added));
    }

    [Fact]
    public void An_added_flight_is_scheduled_until_its_approach_begins()
    {
        var day = CalmDay(_first);

        day.Add(_third);

        Assert.Equal(FlightStatus.Scheduled, OutcomeOf(day, 3).Status);
    }

    [Fact]
    public void Outcomes_stay_in_flight_order_when_a_flight_is_added()
    {
        var day = CalmDay(_first, _third);

        day.Add(_second);

        Assert.Equal([1, 2, 3], day.Outcomes.Select(outcome => outcome.Flight.Value));
    }

    [Fact]
    public void A_flight_whose_approach_has_already_begun_cannot_be_added()
    {
        var day = CalmDay(_first);

        day.RunUntil(At(6, 10));

        Assert.Throws<InvalidOperationException>(() => day.Add(_second));
    }

    [Fact]
    public void A_flight_whose_approach_begins_right_now_can_be_added()
    {
        var day = CalmDay(_first);
        var approach = day.ApproachTimeOf(_second);

        day.RunUntil(approach);
        day.Add(_second);
        day.RunToEnd();

        Assert.Equal(FlightStatus.Departed, OutcomeOf(day, 2).Status);
    }

    [Fact]
    public void A_flight_cannot_be_added_twice()
    {
        var day = CalmDay(_first);

        Assert.Throws<ArgumentException>(() => day.Add(_first));
    }

    [Fact]
    public void A_flight_for_a_gate_the_airfield_does_not_have_cannot_be_added()
    {
        var day = CalmDay(_first);

        Assert.Throws<ArgumentException>(() => day.Add(Visit(9, AircraftSizeClass.Medium, 9, At(8, 0), At(9, 0))));
    }

    [Fact]
    public void The_approach_time_of_a_flight_for_a_gate_the_airfield_does_not_have_is_refused()
    {
        var day = CalmDay(_first);

        Assert.Throws<ArgumentException>(() => day.ApproachTimeOf(Visit(9, AircraftSizeClass.Medium, 9, At(8, 0), At(9, 0))));
    }

    [Fact]
    public void Removing_a_scheduled_flight_is_the_same_as_never_having_had_it()
    {
        var never = CalmDay(_first, _third);
        var removed = CalmDay(_first, _second, _third);

        Assert.True(removed.RemoveScheduled(_second.Id));
        never.RunToEnd();
        removed.RunToEnd();

        Assert.Equal(Described(never), Described(removed));
        Assert.Equal(never.RunwayMovements, removed.RunwayMovements);
    }

    [Fact]
    public void A_removed_flight_never_lands()
    {
        var day = CalmDay(_first, _second);

        day.RemoveScheduled(_second.Id);
        day.RunToEnd();

        Assert.DoesNotContain(day.RunwayMovements, movement => movement.Request.Flight == _second.Id);
        Assert.DoesNotContain(day.Outcomes, outcome => outcome.Flight == _second.Id);
    }

    [Fact]
    public void A_removed_flight_can_be_added_back()
    {
        var always = CalmDay(_first, _second);
        var readded = CalmDay(_first, _second);

        readded.RemoveScheduled(_second.Id);
        readded.Add(_second);
        always.RunToEnd();
        readded.RunToEnd();

        Assert.Equal(Described(always), Described(readded));
    }

    [Fact]
    public void A_flight_that_has_begun_its_approach_cannot_be_removed()
    {
        var day = CalmDay(_first);

        day.RunUntil(day.ApproachTimeOf(_first));

        Assert.False(day.RemoveScheduled(_first.Id));
        day.RunToEnd();
        Assert.Equal(FlightStatus.Departed, OutcomeOf(day, 1).Status);
    }

    [Fact]
    public void A_flight_that_has_departed_cannot_be_removed()
    {
        var day = CalmDay(_first);

        day.RunToEnd();
        var before = Described(day);

        Assert.False(day.RemoveScheduled(_first.Id));
        Assert.Equal(before, Described(day));
    }

    [Fact]
    public void A_flight_that_is_not_there_cannot_be_removed()
    {
        var day = CalmDay(_first);

        Assert.False(day.RemoveScheduled(new FlightId(99)));
    }

    [Fact]
    public void A_flight_cannot_be_removed_twice()
    {
        var day = CalmDay(_first, _second);

        Assert.True(day.RemoveScheduled(_second.Id));
        Assert.False(day.RemoveScheduled(_second.Id));
    }
}
