using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class SimulationTimeArithmeticTests
{
    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    [Fact]
    public void Minus_gives_the_duration_between_two_times() =>
        Assert.Equal(Seconds(40), Seconds(100).Minus(Seconds(60)));

    [Fact]
    public void Minus_can_go_below_zero() =>
        Assert.Equal(Seconds(-20), Seconds(40).Minus(Seconds(60)));

    [Fact]
    public void Max_returns_the_later_of_two_times()
    {
        Assert.Equal(Seconds(90), SimulationTime.Max(Seconds(30), Seconds(90)));
        Assert.Equal(Seconds(90), SimulationTime.Max(Seconds(90), Seconds(30)));
    }

    [Fact]
    public void Max_of_equal_times_is_that_time() =>
        Assert.Equal(Seconds(5), SimulationTime.Max(Seconds(5), Seconds(5)));
}
