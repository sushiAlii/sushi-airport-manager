using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DiscardFinishedTests
{
    private static readonly Flight _first = Visit(1, AircraftSizeClass.Medium, 1, At(6, 0), At(7, 0));
    private static readonly Flight _second = Visit(2, AircraftSizeClass.Medium, 2, At(9, 0), At(10, 0));

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime At(int hour, int minute) => Seconds((hour * 3_600) + (minute * 60));

    private static Flight Visit(int id, AircraftSizeClass size, int gate, SimulationTime arrival, SimulationTime departure) =>
        new(new FlightId(id), new AirlineId(1), size, new GateId(gate), arrival, departure);

    private static DaySimulation CalmDay(params Flight[] flights) =>
        new(Schedule.Create(flights, SampleAirfields.Prototype()).Value, DayRules.Calm, seed: 1);

    private static SimulationTime TakeoffRollEnd => Seconds(25_255).Plus(RunwayTimings.Default.OccupancyFor(MovementKind.Departure, AircraftSizeClass.Medium));

    [Fact]
    public void A_flight_discarded_before_its_fuel_limit_leaves_no_event_that_can_fire_later()
    {
        var quickTurn = Visit(1, AircraftSizeClass.Light, 1, At(6, 0), At(6, 25));
        var day = CalmDay(quickTurn);

        day.RunUntil(At(6, 27));
        var discarded = day.DiscardFinished();
        var later = Record.Exception(() => day.RunUntil(At(8, 0)));

        Assert.Equal(1, discarded);
        Assert.Null(later);
    }

    [Fact]
    public void Nothing_is_discarded_while_flights_are_scheduled_or_flying()
    {
        var day = CalmDay(_first, _second);

        day.RunUntil(Seconds(21_700));

        Assert.Equal(0, day.DiscardFinished());
        Assert.Equal(2, day.FlightCount);
    }

    [Fact]
    public void A_departed_flight_is_kept_until_its_takeoff_roll_is_done()
    {
        var day = CalmDay(_first);

        day.RunUntil(Seconds(25_255));

        Assert.Equal(FlightStatus.Departed, day.Outcomes.Single().Status);
        Assert.Equal(0, day.DiscardFinished());
    }

    [Fact]
    public void A_departed_flight_is_discarded_once_its_takeoff_roll_is_done()
    {
        var day = CalmDay(_first);

        day.RunUntil(TakeoffRollEnd);

        Assert.Equal(1, day.DiscardFinished());
        Assert.Equal(0, day.FlightCount);
        Assert.Empty(day.Outcomes);
    }

    [Fact]
    public void A_diverted_flight_is_discarded_straight_away()
    {
        var flights = Enumerable
            .Range(1, 25)
            .Select(number => Visit(number, AircraftSizeClass.Medium, number, At(6, 0), At(7, 0)));
        var day = new DaySimulation(Schedule.Create(flights, TestAirfields.ManyGates(25)).Value, DayRules.Calm, seed: 1);

        day.RunUntil(Seconds((6 * 3_600) - 115 + (31 * 60)));
        var discarded = day.DiscardFinished();

        Assert.Equal(5, discarded);
        Assert.DoesNotContain(day.Outcomes, outcome => outcome.Status == FlightStatus.Diverted);
    }

    [Fact]
    public void Discarding_leaves_the_other_flights_untouched()
    {
        var day = CalmDay(_first, _second);

        day.RunUntil(TakeoffRollEnd);
        var before = TestOutcomes.Describe(day.Outcomes.Single(outcome => outcome.Flight == _second.Id));

        day.DiscardFinished();

        Assert.Equal(before, TestOutcomes.Describe(day.Outcomes.Single()));
        Assert.True(day.Contains(_second.Id));
        Assert.False(day.Contains(_first.Id));
    }

    [Fact]
    public void Discarding_twice_discards_nothing_the_second_time()
    {
        var day = CalmDay(_first);

        day.RunUntil(TakeoffRollEnd);
        day.DiscardFinished();

        Assert.Equal(0, day.DiscardFinished());
    }

    [Fact]
    public void Discarding_does_not_change_how_the_rest_of_a_busy_day_unfolds()
    {
        var schedule = TestSchedules.Busy(7, 70, airlines: 3);
        var untouched = new DaySimulation(schedule, DayRules.Default, seed: 3);
        var trimmed = new DaySimulation(schedule, DayRules.Default, seed: 3);

        untouched.RunToEnd();

        for (var time = 600; time <= 100_000; time += 600)
        {
            trimmed.RunUntil(Seconds(time));
            trimmed.DiscardFinished();
        }

        Assert.Equal(untouched.Milestones, trimmed.Milestones);
        Assert.Equal(untouched.RunwayMovements, trimmed.RunwayMovements);
    }

    [Fact]
    public void A_day_that_is_fully_over_leaves_nothing_behind()
    {
        var day = new DaySimulation(TestSchedules.Busy(7, 70, airlines: 3), DayRules.Default, seed: 3);

        day.RunUntil(Seconds(100_000));
        day.DiscardFinished();

        Assert.Equal(0, day.FlightCount);
    }

    [Fact]
    public void Contains_knows_which_flights_the_simulation_holds()
    {
        var day = CalmDay(_first);

        Assert.True(day.Contains(_first.Id));
        Assert.False(day.Contains(new FlightId(99)));
    }

    [Fact]
    public void Scheduled_flights_lists_only_flights_that_have_not_begun_their_approach_in_id_order()
    {
        var day = CalmDay(_first, _second);

        Assert.Equal([_first.Id, _second.Id], day.ScheduledFlights);

        day.RunUntil(day.ApproachTimeOf(_first));

        Assert.Equal([_second.Id], day.ScheduledFlights);
    }

    [Fact]
    public void A_flights_outcome_can_be_read_on_its_own()
    {
        var day = CalmDay(_first, _second);

        Assert.Equal(_second.Id, day.OutcomeOf(_second.Id).Flight);
    }

    [Fact]
    public void The_outcome_of_a_flight_that_is_not_there_is_refused()
    {
        var day = CalmDay(_first);

        Assert.Throws<ArgumentException>(() => day.OutcomeOf(new FlightId(99)));
    }
}
