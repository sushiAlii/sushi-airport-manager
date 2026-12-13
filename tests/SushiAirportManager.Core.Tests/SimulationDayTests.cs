using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class SimulationDayTests
{
    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    [Fact]
    public void A_day_is_twenty_four_hours() =>
        Assert.Equal(Hours(24), SimulationDay.Length);

    [Fact]
    public void Day_zero_starts_at_the_beginning_of_time() =>
        Assert.Equal(SimulationTime.Zero, new SimulationDay(0).Start);

    [Theory]
    [InlineData(1, 24)]
    [InlineData(3, 72)]
    [InlineData(10, 240)]
    public void A_day_starts_a_whole_number_of_days_in(int day, double expectedHours) =>
        Assert.Equal(Hours(expectedHours), new SimulationDay(day).Start);

    [Fact]
    public void The_next_day_is_one_more() =>
        Assert.Equal(new SimulationDay(5), new SimulationDay(4).Next);

    [Fact]
    public void A_time_of_day_is_placed_inside_its_day() =>
        Assert.Equal(Hours(72 + 6.5), new SimulationDay(3).At(Hours(6.5)));

    [Fact]
    public void A_time_of_day_past_twenty_four_hours_runs_into_the_next_day() =>
        Assert.Equal(Hours(24 + 26.25), new SimulationDay(1).At(Hours(26.25)));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5.99, 0)]
    [InlineData(23.999, 0)]
    [InlineData(24, 1)]
    [InlineData(26, 1)]
    [InlineData(47.99, 1)]
    [InlineData(48, 2)]
    [InlineData(100, 4)]
    public void The_day_of_a_time_is_found_by_whole_days(double hours, int expectedDay) =>
        Assert.Equal(new SimulationDay(expectedDay), SimulationDay.Of(Hours(hours)));

    [Fact]
    public void The_last_millisecond_of_a_day_still_belongs_to_it() =>
        Assert.Equal(new SimulationDay(2), SimulationDay.Of(new SimulationDay(3).Start.Minus(new SimulationTime(1))));

    [Fact]
    public void The_time_within_the_day_is_what_remains() =>
        Assert.Equal(Hours(2.5), SimulationDay.TimeOfDay(Hours(48 + 2.5)));

    [Theory]
    [InlineData(-0.001, -1, 23.999)]
    [InlineData(-1, -1, 23)]
    [InlineData(-24, -1, 0)]
    [InlineData(-24.5, -2, 23.5)]
    public void A_time_before_the_start_belongs_to_an_earlier_day(double hours, int expectedDay, double expectedTimeOfDay)
    {
        var time = Hours(hours);

        Assert.Equal(new SimulationDay(expectedDay), SimulationDay.Of(time));
        Assert.Equal(Hours(expectedTimeOfDay), SimulationDay.TimeOfDay(time));
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(-7.25)]
    [InlineData(-30)]
    [InlineData(0)]
    [InlineData(61.5)]
    public void A_day_and_a_time_of_day_always_round_trip_even_before_the_start(double hours)
    {
        var time = Hours(hours);

        Assert.Equal(time, SimulationDay.Of(time).At(SimulationDay.TimeOfDay(time)));
    }

    [Fact]
    public void A_day_and_a_time_of_day_round_trip()
    {
        var time = Hours(24 * 6 + 13.75);

        var day = SimulationDay.Of(time);

        Assert.Equal(time, day.At(SimulationDay.TimeOfDay(time)));
    }
}
