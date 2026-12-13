using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ReplayClockTests
{
    private static readonly SimulationTime _dayStart = SimulationTime.FromSeconds(6 * 3_600);
    private static readonly SimulationTime _dayEnd = SimulationTime.FromSeconds(10 * 3_600);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static ReplayClock NewClock() => new(_dayStart, _dayEnd);

    [Fact]
    public void A_new_clock_sits_at_the_start_of_the_day_at_normal_speed()
    {
        var clock = NewClock();

        Assert.Equal(_dayStart, clock.Now);
        Assert.Equal(ReplaySpeed.X1, clock.Speed);
        Assert.False(clock.Finished);
    }

    [Fact]
    public void At_normal_speed_a_real_second_is_two_simulated_minutes()
    {
        var clock = NewClock();

        clock.Advance(1);

        Assert.Equal(_dayStart.Plus(Seconds(120)), clock.Now);
    }

    [Theory]
    [InlineData(ReplaySpeed.X1, 120)]
    [InlineData(ReplaySpeed.X2, 240)]
    [InlineData(ReplaySpeed.X4, 480)]
    [InlineData(ReplaySpeed.Paused, 0)]
    public void Each_speed_scales_how_far_a_real_second_goes(ReplaySpeed speed, double simulatedSeconds)
    {
        var clock = NewClock();
        clock.SetSpeed(speed);

        clock.Advance(1);

        Assert.Equal(_dayStart.Plus(Seconds(simulatedSeconds)), clock.Now);
    }

    [Fact]
    public void Advancing_in_small_steps_gives_the_same_time_as_one_big_step()
    {
        var steppedClock = NewClock();
        var singleClock = NewClock();

        for (var step = 0; step < 10; step++)
        {
            steppedClock.Advance(0.5);
        }

        singleClock.Advance(5);

        Assert.Equal(singleClock.Now, steppedClock.Now);
    }

    [Fact]
    public void The_clock_stops_at_the_end_of_the_day_and_reports_finished()
    {
        var clock = NewClock();

        clock.Advance(1_000_000);

        Assert.Equal(_dayEnd, clock.Now);
        Assert.True(clock.Finished);
    }

    [Fact]
    public void Advancing_a_finished_clock_changes_nothing()
    {
        var clock = NewClock();
        clock.Advance(1_000_000);

        clock.Advance(10);

        Assert.Equal(_dayEnd, clock.Now);
        Assert.True(clock.Finished);
    }

    [Fact]
    public void Reaching_the_end_exactly_counts_as_finished()
    {
        var clock = NewClock();

        clock.Advance(120);

        Assert.Equal(_dayEnd, clock.Now);
        Assert.True(clock.Finished);
    }

    [Fact]
    public void Seeking_jumps_to_that_time()
    {
        var clock = NewClock();

        clock.Seek(_dayStart.Plus(Seconds(5_000)));

        Assert.Equal(_dayStart.Plus(Seconds(5_000)), clock.Now);
    }

    [Fact]
    public void Seeking_outside_the_day_is_clamped_to_its_ends()
    {
        var clock = NewClock();

        clock.Seek(_dayStart.Minus(Seconds(100)));
        var beforeStart = clock.Now;
        clock.Seek(_dayEnd.Plus(Seconds(100)));

        Assert.Equal(_dayStart, beforeStart);
        Assert.Equal(_dayEnd, clock.Now);
    }

    [Fact]
    public void Seeking_back_from_the_end_makes_the_clock_unfinished_again()
    {
        var clock = NewClock();
        clock.Advance(1_000_000);

        clock.Seek(_dayStart);

        Assert.False(clock.Finished);
    }

    [Fact]
    public void Restarting_returns_to_the_start_without_changing_the_speed()
    {
        var clock = NewClock();
        clock.SetSpeed(ReplaySpeed.X4);
        clock.Advance(1_000_000);

        clock.Restart();

        Assert.Equal(_dayStart, clock.Now);
        Assert.Equal(ReplaySpeed.X4, clock.Speed);
        Assert.False(clock.Finished);
    }

    [Fact]
    public void A_clock_cannot_run_backwards()
    {
        var clock = NewClock();

        var failure = Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1));

        Assert.Contains("realSeconds", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_day_cannot_end_before_it_starts()
    {
        Assert.Throws<ArgumentException>(() => new ReplayClock(_dayEnd, _dayStart));
    }

    [Fact]
    public void An_empty_day_is_finished_from_the_start()
    {
        var clock = new ReplayClock(_dayStart, _dayStart);

        Assert.True(clock.Finished);
    }
}
