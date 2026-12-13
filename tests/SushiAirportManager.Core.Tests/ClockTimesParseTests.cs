using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ClockTimesParseTests
{
    private static SimulationTime At(int hour, int minute) =>
        SimulationTime.FromSeconds((hour * 3_600) + (minute * 60));

    [Theory]
    [InlineData("06:05", 6, 5)]
    [InlineData("6:05", 6, 5)]
    [InlineData("00:00", 0, 0)]
    [InlineData("23:59", 23, 59)]
    [InlineData("26:05", 26, 5)]
    [InlineData("  08:30  ", 8, 30)]
    public void Hours_and_minutes_parse_to_a_time_of_day(string text, int hour, int minute)
    {
        var result = ClockTimes.Parse(text);

        Assert.True(result.IsSuccess);
        Assert.Equal(At(hour, minute), result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0605")]
    [InlineData("6:5")]
    [InlineData("06:")]
    [InlineData(":30")]
    [InlineData("ab:cd")]
    [InlineData("-1:00")]
    [InlineData("06:05:09")]
    [InlineData("06.05")]
    [InlineData("+6:05")]
    public void Text_that_is_not_hours_and_minutes_is_rejected(string text)
    {
        var result = ClockTimes.Parse(text);

        Assert.False(result.IsSuccess);
        Assert.Equal(ClockTimeIssue.NotHoursAndMinutes, result.Error);
    }

    [Theory]
    [InlineData("06:60")]
    [InlineData("06:99")]
    public void Minutes_of_sixty_or_more_are_rejected(string text)
    {
        var result = ClockTimes.Parse(text);

        Assert.False(result.IsSuccess);
        Assert.Equal(ClockTimeIssue.MinutesOutOfRange, result.Error);
    }

    [Fact]
    public void Hours_beyond_two_digits_are_rejected()
    {
        var result = ClockTimes.Parse("100:00");

        Assert.False(result.IsSuccess);
        Assert.Equal(ClockTimeIssue.NotHoursAndMinutes, result.Error);
    }

    [Fact]
    public void Every_minute_of_the_first_two_days_survives_a_round_trip_through_format()
    {
        for (var minute = 0; minute < 48 * 60; minute++)
        {
            var time = SimulationTime.FromSeconds(minute * 60);

            var parsed = ClockTimes.Parse(ClockTimes.Format(time));

            Assert.True(parsed.IsSuccess);
            Assert.Equal(time, parsed.Value);
        }
    }
}
