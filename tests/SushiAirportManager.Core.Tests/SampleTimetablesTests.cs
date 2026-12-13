using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class SampleTimetablesTests
{
    [Fact]
    public void The_morning_rush_has_twelve_slots() =>
        Assert.Equal(12, SampleTimetables.MorningRush().Slots.Count);

    [Fact]
    public void The_first_day_of_the_morning_rush_is_exactly_the_sample_schedule() =>
        Assert.Equal(
            SampleSchedules.MorningRush().Flights,
            SampleTimetables.MorningRush().FlightsOnDay(new SimulationDay(0)));

    [Fact]
    public void Every_later_day_repeats_the_pattern_shifted_by_whole_days()
    {
        var timetable = SampleTimetables.MorningRush();
        var first = timetable.FlightsOnDay(new SimulationDay(0));

        var third = timetable.FlightsOnDay(new SimulationDay(2));

        Assert.Equal(first.Count, third.Count);
        Assert.All(
            first.Zip(third),
            pair =>
            {
                Assert.Equal(pair.First.Arrival.Plus(SimulationDay.Length).Plus(SimulationDay.Length), pair.Second.Arrival);
                Assert.Equal(pair.First.Departure.Plus(SimulationDay.Length).Plus(SimulationDay.Length), pair.Second.Departure);
                Assert.Equal(pair.First.Size, pair.Second.Size);
                Assert.Equal(pair.First.Gate, pair.Second.Gate);
            });
    }

    [Fact]
    public void A_week_of_the_morning_rush_forms_a_valid_schedule()
    {
        var timetable = SampleTimetables.MorningRush();
        var week = TimetableGenerator.Generate(timetable, GeneratorCursor.Start, new SimulationDay(6).Start).Flights;

        Assert.Equal(7 * 12, week.Count);
        Assert.True(Schedule.Create(week, timetable.Airfield).IsSuccess);
    }

    [Fact]
    public void A_week_of_the_morning_rush_plays_through_with_every_flight_departed()
    {
        var timetable = SampleTimetables.MorningRush();
        var week = TimetableGenerator.Generate(timetable, GeneratorCursor.Start, new SimulationDay(6).Start).Flights;
        var day = new DaySimulation(Schedule.Create(week, timetable.Airfield).Value, DayRules.Default, seed: 4);

        day.RunToEnd();

        Assert.All(day.Outcomes, outcome => Assert.Equal(FlightStatus.Departed, outcome.Status));
    }
}
