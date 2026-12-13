using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TimetableGeneratorTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static SimulationTime At(int hour, int minute = 0) => SimulationTime.FromSeconds((hour * 3_600) + (minute * 60));

    private static SimulationTime DayStart(int day) => new SimulationDay(day).Start;

    private static TimetableSlot Slot(int id, int gate, int arrivalHour, int departureHour, AircraftSizeClass size = AircraftSizeClass.Medium) =>
        new(new SlotId(id), new AirlineId(1), size, new GateId(gate), At(arrivalHour), At(departureHour));

    private static Timetable Daily() =>
        Timetable.Create([Slot(1, 1, 6, 7), Slot(2, 2, 8, 9), Slot(3, 1, 22, 25)], _airfield).Value;

    private static GeneratedFlights Generate(Timetable timetable, GeneratorCursor cursor, SimulationTime horizon) =>
        TimetableGenerator.Generate(timetable, cursor, horizon);

    [Fact]
    public void Generation_starts_on_day_zero() =>
        Assert.Equal(new GeneratorCursor(new SimulationDay(0)), GeneratorCursor.Start);

    [Fact]
    public void A_horizon_at_the_start_of_the_first_day_generates_that_day()
    {
        var generated = Generate(Daily(), GeneratorCursor.Start, DayStart(0));

        Assert.Equal(Daily().FlightsOnDay(new SimulationDay(0)), generated.Flights);
        Assert.Equal(new GeneratorCursor(new SimulationDay(1)), generated.Cursor);
    }

    [Fact]
    public void A_horizon_before_the_next_day_starts_generates_nothing()
    {
        var cursor = new GeneratorCursor(new SimulationDay(5));

        var generated = Generate(Daily(), cursor, DayStart(5).Minus(new SimulationTime(1)));

        Assert.Empty(generated.Flights);
        Assert.Equal(cursor, generated.Cursor);
    }

    [Fact]
    public void Every_day_that_has_started_by_the_horizon_is_generated()
    {
        var generated = Generate(Daily(), GeneratorCursor.Start, DayStart(2).Plus(At(3)));

        var days = generated.Flights.Select(flight => FlightNumbering.DayOf(flight.Id).Value).Distinct().ToList();

        Assert.Equal([0, 1, 2], days);
        Assert.Equal(9, generated.Flights.Count);
        Assert.Equal(new GeneratorCursor(new SimulationDay(3)), generated.Cursor);
    }

    [Fact]
    public void Generated_flights_are_in_day_then_arrival_order()
    {
        var generated = Generate(Daily(), GeneratorCursor.Start, DayStart(3));

        var arrivals = generated.Flights.Select(flight => flight.Arrival).ToList();

        Assert.Equal(arrivals.Order().ToList(), arrivals);
    }

    [Fact]
    public void Asking_again_with_the_same_horizon_generates_nothing_new()
    {
        var first = Generate(Daily(), GeneratorCursor.Start, DayStart(2));

        var second = Generate(Daily(), first.Cursor, DayStart(2));

        Assert.Empty(second.Flights);
        Assert.Equal(first.Cursor, second.Cursor);
    }

    [Fact]
    public void A_later_horizon_continues_where_the_last_call_stopped()
    {
        var first = Generate(Daily(), GeneratorCursor.Start, DayStart(1));

        var second = Generate(Daily(), first.Cursor, DayStart(3));

        Assert.Equal([2, 3], second.Flights.Select(flight => FlightNumbering.DayOf(flight.Id).Value).Distinct());
        Assert.Equal(new GeneratorCursor(new SimulationDay(4)), second.Cursor);
    }

    [Fact]
    public void Generating_a_week_at_once_equals_generating_it_a_day_at_a_time()
    {
        var atOnce = Generate(Daily(), GeneratorCursor.Start, DayStart(6));

        var stepwise = new List<Flight>();
        var cursor = GeneratorCursor.Start;

        foreach (var day in Enumerable.Range(0, 7))
        {
            var step = Generate(Daily(), cursor, DayStart(day));
            stepwise.AddRange(step.Flights);
            cursor = step.Cursor;
        }

        Assert.Equal(atOnce.Flights, stepwise);
        Assert.Equal(atOnce.Cursor, cursor);
    }

    [Fact]
    public void Replacing_the_timetable_changes_only_days_not_yet_generated()
    {
        var original = Daily();
        var changed = original.WithoutSlot(new SlotId(2)).WithSlot(Slot(4, 3, 12, 14, AircraftSizeClass.Heavy)).Value;

        var before = Generate(original, GeneratorCursor.Start, DayStart(1));
        var after = Generate(changed, before.Cursor, DayStart(3));

        Assert.Equal(original.FlightsOnDay(new SimulationDay(0)).Concat(original.FlightsOnDay(new SimulationDay(1))), before.Flights);
        Assert.Equal(changed.FlightsOnDay(new SimulationDay(2)).Concat(changed.FlightsOnDay(new SimulationDay(3))), after.Flights);
        Assert.DoesNotContain(after.Flights, flight => FlightNumbering.SlotOf(flight.Id) == new SlotId(2));
    }

    [Fact]
    public void Removing_a_slot_leaves_every_other_flight_and_its_luck_unchanged()
    {
        var withAll = Daily();
        var withoutOne = withAll.WithoutSlot(new SlotId(1));
        var day = new SimulationDay(4);

        var before = withAll.FlightsOnDay(day).Single(flight => FlightNumbering.SlotOf(flight.Id) == new SlotId(2));
        var after = withoutOne.FlightsOnDay(day).Single(flight => FlightNumbering.SlotOf(flight.Id) == new SlotId(2));

        Assert.Equal(before, after);
        Assert.Equal(FlightLuck.Draw(DayRules.Default, 7, before), FlightLuck.Draw(DayRules.Default, 7, after));
    }

    [Fact]
    public void The_same_slot_on_different_days_has_its_own_luck()
    {
        var timetable = Daily();
        var luck = Enumerable.Range(0, 10)
            .Select(day => FlightLuck.Draw(DayRules.Default, 7, timetable.FlightsOnDay(new SimulationDay(day))[0]))
            .Distinct()
            .Count();

        Assert.True(luck > 1);
    }

    [Fact]
    public void A_generated_week_forms_a_valid_schedule()
    {
        var flights = Generate(Daily(), GeneratorCursor.Start, DayStart(6)).Flights;

        Assert.True(Schedule.Create(flights, _airfield).IsSuccess);
    }

    [Fact]
    public void A_generated_week_plays_through_the_day_simulation_with_every_flight_departed()
    {
        var flights = Generate(Daily(), GeneratorCursor.Start, DayStart(6)).Flights;
        var day = new DaySimulation(Schedule.Create(flights, _airfield).Value, DayRules.Calm, seed: 1);

        day.RunToEnd();

        Assert.Equal(flights.Count, day.Outcomes.Count);
        Assert.All(day.Outcomes, outcome => Assert.Equal(FlightStatus.Departed, outcome.Status));
    }

    [Fact]
    public void A_horizon_a_year_ahead_is_still_allowed() =>
        Assert.Equal(366 * 3, Generate(Daily(), GeneratorCursor.Start, DayStart(365)).Flights.Count);

    [Fact]
    public void A_horizon_more_than_a_year_ahead_is_refused_instead_of_generating_forever() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Generate(Daily(), GeneratorCursor.Start, DayStart(366)));

    [Fact]
    public void The_largest_possible_horizon_is_refused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Generate(Daily(), GeneratorCursor.Start, new SimulationTime(long.MaxValue)));

    [Fact]
    public void The_limit_counts_from_the_cursor_not_from_the_start()
    {
        var cursor = new GeneratorCursor(new SimulationDay(1_000));

        var generated = Generate(Daily(), cursor, DayStart(1_000 + 365));

        Assert.Equal(new GeneratorCursor(new SimulationDay(1_366)), generated.Cursor);
    }

    [Fact]
    public void The_cursor_is_plain_data_that_compares_by_value() =>
        Assert.Equal(new GeneratorCursor(new SimulationDay(2)), new GeneratorCursor(new SimulationDay(2)));
}
