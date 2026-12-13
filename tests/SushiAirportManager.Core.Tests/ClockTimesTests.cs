using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ClockTimesTests
{
    private static SimulationTime At(int hour, int minute, double second = 0) =>
        SimulationTime.FromSeconds((hour * 3_600) + (minute * 60) + second);

    [Theory]
    [InlineData(0, 0, "00:00")]
    [InlineData(6, 5, "06:05")]
    [InlineData(23, 59, "23:59")]
    public void A_time_of_day_shows_as_hours_and_minutes(int hour, int minute, string expected)
    {
        Assert.Equal(expected, ClockTimes.Format(At(hour, minute)));
    }

    [Fact]
    public void Hours_past_midnight_keep_counting_instead_of_wrapping()
    {
        Assert.Equal("26:05", ClockTimes.Format(At(26, 5)));
    }

    [Fact]
    public void Seconds_are_dropped_not_rounded_up()
    {
        Assert.Equal("06:05", ClockTimes.Format(At(6, 5, 59.9)));
    }

    [Theory]
    [InlineData(0, 0, 0, "00:00:00")]
    [InlineData(6, 5, 9, "06:05:09")]
    [InlineData(26, 5, 59, "26:05:59")]
    public void A_time_with_seconds_shows_hours_minutes_and_seconds(int hour, int minute, int second, string expected)
    {
        Assert.Equal(expected, ClockTimes.FormatWithSeconds(At(hour, minute, second)));
    }

    [Fact]
    public void Fractions_of_a_second_are_dropped()
    {
        Assert.Equal("06:05:09", ClockTimes.FormatWithSeconds(At(6, 5, 9.999)));
    }

    [Fact]
    public void A_time_before_the_start_of_the_day_cannot_be_shown()
    {
        var beforeMidnight = new SimulationTime(-1);

        Assert.Throws<ArgumentOutOfRangeException>(() => ClockTimes.Format(beforeMidnight));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClockTimes.FormatWithSeconds(beforeMidnight));
    }
}
