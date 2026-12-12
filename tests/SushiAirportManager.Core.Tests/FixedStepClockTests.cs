using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FixedStepClockTests
{
    private static FixedStepClock ClockWithStepOfOneSecond() => new(SimulationTime.FromSeconds(1));

    [Fact]
    public void Real_time_is_converted_into_whole_steps()
    {
        var clock = ClockWithStepOfOneSecond();

        var steps = clock.Advance(3.5).ToList();

        Assert.Equal(3, steps.Count);
        Assert.Equal(SimulationTime.FromSeconds(3), clock.Now);
    }

    [Fact]
    public void Leftover_time_carries_into_the_next_advance()
    {
        var clock = ClockWithStepOfOneSecond();

        var steps = clock.Advance(0.6).Concat(clock.Advance(0.6)).ToList();

        Assert.Single(steps);
    }

    [Fact]
    public void Speed_multiplier_scales_simulated_time()
    {
        var clock = ClockWithStepOfOneSecond();
        clock.SpeedMultiplier = 4;

        var steps = clock.Advance(1).ToList();

        Assert.Equal(4, steps.Count);
    }
}
