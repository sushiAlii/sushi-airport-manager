using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Airlines;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirlineRelationsTests
{
    private static readonly AirlineId _first = new(1);
    private static readonly AirlineId _second = new(2);

    private static Schedule ScheduleOf(params (int Flight, int Airline)[] flights) =>
        Schedule.Create(
            flights.Select(entry => new Flight(
                new FlightId(entry.Flight),
                new AirlineId(entry.Airline),
                AircraftSizeClass.Medium,
                new GateId(entry.Flight),
                SimulationTime.FromSeconds(6 * 3_600),
                SimulationTime.FromSeconds(9 * 3_600))),
            TestAirfields.ManyGates(12)).Value;

    private static Schedule FourFlightsForTheFirstAirline() => ScheduleOf((1, 1), (2, 1), (3, 1), (4, 1));

    private static Scoring.LateArrival LateArrival(int flight) =>
        new(new FlightId(flight), SimulationTime.FromSeconds(1_200), []);

    private static Scoring.LateDeparture LateDeparture(int flight) =>
        new(new FlightId(flight), SimulationTime.FromSeconds(1_200), []);

    private static Scoring.Diverted Divert(int flight) =>
        new(new FlightId(flight), Money.Zero, []);

    private static DayScore ScoreWith(bool gridlocked, params FlightProblem[] problems) =>
        new(
            FlightCount: 0,
            ArrivalsOnTime: 0,
            DeparturesOnTime: 0,
            DivertedFlights: problems.OfType<Scoring.Diverted>().Count(),
            Gridlocked: gridlocked,
            LandingRevenue: Money.Zero,
            PassengerRevenue: Money.Zero,
            Passengers: 0,
            Problems: problems);

    private static AirlineRelations Relations(RelationRules? rules = null, params int[] airlines) =>
        AirlineRelations.Start(airlines.Select(airline => new AirlineId(airline)), rules ?? RelationRules.Default);

    private static int SatisfactionAfter(Schedule schedule, DayScore score, RelationRules? rules = null, int airline = 1) =>
        Relations(rules, 1, 2).AfterDay(schedule, score).Relations.SatisfactionOf(new AirlineId(airline));

    [Fact]
    public void Every_airline_starts_at_the_starting_satisfaction_and_none_has_left()
    {
        var relations = Relations(null, 1, 2);

        Assert.Equal(RelationRules.Default.Start, relations.SatisfactionOf(_first));
        Assert.Equal(RelationRules.Default.Start, relations.SatisfactionOf(_second));
        Assert.Equal([_first, _second], relations.Active);
        Assert.False(relations.HasLeft(_first));
        Assert.False(relations.Abandoned);
    }

    [Fact]
    public void Relations_can_start_from_the_airlines_in_a_schedule()
    {
        var relations = AirlineRelations.For(ScheduleOf((1, 2), (2, 1), (3, 2)), RelationRules.Default);

        Assert.Equal([_first, _second], relations.Active);
    }

    [Fact]
    public void A_perfect_day_raises_satisfaction_by_ten() =>
        Assert.Equal(80, SatisfactionAfter(FourFlightsForTheFirstAirline(), ScoreWith(gridlocked: false)));

    [Fact]
    public void A_day_that_is_eighty_percent_punctual_changes_nothing()
    {
        var schedule = ScheduleOf((1, 1), (2, 1), (3, 1), (4, 1), (5, 1));

        Assert.Equal(70, SatisfactionAfter(schedule, ScoreWith(gridlocked: false, LateArrival(1), LateDeparture(2))));
    }

    [Fact]
    public void A_day_that_is_half_punctual_costs_fifteen()
    {
        var schedule = ScheduleOf((1, 1), (2, 1));

        Assert.Equal(55, SatisfactionAfter(schedule, ScoreWith(gridlocked: false, LateArrival(1), LateDeparture(2))));
    }

    [Fact]
    public void A_diverted_flight_counts_as_late_twice_and_costs_a_diversion_penalty()
    {
        var after = SatisfactionAfter(FourFlightsForTheFirstAirline(), ScoreWith(gridlocked: false, Divert(1)));

        Assert.Equal(70 - 3 - 10, after);
    }

    [Fact]
    public void Gridlock_costs_every_airline_that_flew()
    {
        var schedule = ScheduleOf((1, 1), (2, 2));

        var relations = Relations(null, 1, 2).AfterDay(schedule, ScoreWith(gridlocked: true)).Relations;

        Assert.Equal(70 + 10 - 25, relations.SatisfactionOf(_first));
        Assert.Equal(70 + 10 - 25, relations.SatisfactionOf(_second));
    }

    [Fact]
    public void An_airline_with_no_flights_that_day_is_unchanged_even_in_gridlock()
    {
        var schedule = ScheduleOf((1, 1));

        var relations = Relations(null, 1, 2).AfterDay(schedule, ScoreWith(gridlocked: true)).Relations;

        Assert.Equal(70, relations.SatisfactionOf(_second));
    }

    [Fact]
    public void Satisfaction_never_goes_above_the_maximum()
    {
        var rules = RelationRules.Default with { Start = 98 };

        Assert.Equal(100, SatisfactionAfter(FourFlightsForTheFirstAirline(), ScoreWith(gridlocked: false), rules));
    }

    [Fact]
    public void Satisfaction_never_goes_below_zero()
    {
        var rules = RelationRules.Default with { Start = 30 };

        Assert.Equal(0, SatisfactionAfter(FourFlightsForTheFirstAirline(), ScoreWith(gridlocked: true, Divert(1), Divert(2)), rules));
    }

    [Fact]
    public void An_airline_at_the_leaving_line_stays_and_one_below_it_leaves()
    {
        var schedule = ScheduleOf((1, 1), (2, 1));
        var score = ScoreWith(gridlocked: false, LateArrival(1), LateDeparture(2));

        var staying = Relations(RelationRules.Default with { Start = 45 }, 1).AfterDay(schedule, score).Relations;
        var leaving = Relations(RelationRules.Default with { Start = 44 }, 1).AfterDay(schedule, score).Relations;

        Assert.Equal(30, staying.SatisfactionOf(_first));
        Assert.False(staying.HasLeft(_first));
        Assert.Equal(29, leaving.SatisfactionOf(_first));
        Assert.True(leaving.HasLeft(_first));
    }

    [Fact]
    public void An_airline_that_left_is_frozen_and_its_flights_are_dropped()
    {
        var schedule = ScheduleOf((1, 1), (2, 1), (3, 2));

        var left = Relations(null, 1, 2).AfterDay(schedule, ScoreWith(gridlocked: false, Divert(1), Divert(2))).Relations;
        var again = left.AfterDay(schedule, ScoreWith(gridlocked: false)).Relations;

        Assert.True(left.HasLeft(_first));
        Assert.Equal(10, again.SatisfactionOf(_first));
        Assert.Equal(90, again.SatisfactionOf(_second));
        Assert.Equal([3], left.Operating(schedule).Flights.Select(flight => flight.Id.Value));
    }

    [Fact]
    public void The_airport_is_abandoned_when_every_airline_has_left()
    {
        var relations = Relations(RelationRules.Default with { Start = 20 }, 1, 2);

        Assert.True(relations.Abandoned);
        Assert.Empty(relations.Active);
    }

    [Fact]
    public void The_day_explains_each_change()
    {
        var schedule = ScheduleOf((1, 1), (2, 1), (3, 1), (4, 1), (5, 2));
        var score = ScoreWith(gridlocked: true, Divert(1));

        var aftermath = Relations(RelationRules.Default with { Start = 40 }, 1, 2).AfterDay(schedule, score);

        var change = Assert.Single(aftermath.Changes, change => change.Airline == _first);
        Assert.Equal(40, change.Before);
        Assert.Equal(40 - 3 - 10 - 25, change.After);
        Assert.Equal(0.75, change.Punctuality);
        Assert.Equal(1, change.Diversions);
        Assert.True(change.HitByGridlock);
        Assert.True(change.Left);
        Assert.Equal(2, aftermath.Changes.Count);
    }

    [Fact]
    public void A_flight_from_an_unknown_airline_cannot_be_scored()
    {
        var relations = Relations(null, 1);

        Assert.Throws<InvalidOperationException>(() => relations.AfterDay(ScheduleOf((1, 1), (2, 9)), ScoreWith(gridlocked: false)));
    }

    [Fact]
    public void Operating_keeps_every_flight_when_nobody_has_left()
    {
        var schedule = ScheduleOf((1, 1), (2, 2));

        Assert.Equal([1, 2], Relations(null, 1, 2).Operating(schedule).Flights.Select(flight => flight.Id.Value));
    }
}
