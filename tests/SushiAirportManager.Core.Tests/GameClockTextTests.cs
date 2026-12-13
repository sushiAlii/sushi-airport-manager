using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class GameClockTextTests
{
    private static SimulationTime At(int day, int hours, int minutes, int seconds = 0) =>
        new SimulationDay(day).At(SimulationTime.FromSeconds((hours * 3_600) + (minutes * 60) + seconds));

    [Theory]
    [InlineData(0, 0, 0, "Day 1 00:00")]
    [InlineData(0, 6, 42, "Day 1 06:42")]
    [InlineData(1, 6, 42, "Day 2 06:42")]
    [InlineData(9, 23, 59, "Day 10 23:59")]
    public void A_time_reads_as_the_day_and_the_clock(int day, int hours, int minutes, string expected)
    {
        Assert.Equal(expected, GameClockText.Describe(At(day, hours, minutes)));
    }

    [Fact]
    public void Midnight_starts_the_next_day()
    {
        Assert.Equal("Day 1 23:59", GameClockText.Describe(At(0, 23, 59, 59)));
        Assert.Equal("Day 2 00:00", GameClockText.Describe(At(1, 0, 0)));
    }

    [Fact]
    public void The_long_form_adds_seconds()
    {
        Assert.Equal("Day 2 06:42:09", GameClockText.DescribeWithSeconds(At(1, 6, 42, 9)));
    }
}
