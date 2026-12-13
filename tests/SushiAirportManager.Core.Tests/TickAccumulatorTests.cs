using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TickAccumulatorTests
{
    private static int TicksOver(TickAccumulator accumulator, GameSpeed speed, double frameSeconds, int frames)
    {
        var total = 0;

        for (var frame = 0; frame < frames; frame++)
        {
            total += accumulator.Consume(frameSeconds, speed).Ticks;
        }

        return total;
    }

    [Theory]
    [InlineData(GameSpeed.Normal, 60)]
    [InlineData(GameSpeed.Fast, 120)]
    [InlineData(GameSpeed.Fastest, 240)]
    public void One_real_second_runs_a_game_minute_times_the_speed(GameSpeed speed, int expectedTicks)
    {
        var batch = new TickAccumulator().Consume(1.0, speed);

        Assert.Equal(expectedTicks, batch.Ticks);
        Assert.Equal(0, batch.Dropped);
    }

    [Fact]
    public void Paused_runs_nothing_and_banks_nothing()
    {
        var accumulator = new TickAccumulator();

        Assert.Equal(0, accumulator.Consume(5.0, GameSpeed.Paused).Ticks);
        Assert.Equal(0, accumulator.Consume(0.0, GameSpeed.Normal).Ticks);
    }

    [Fact]
    public void A_partial_tick_is_carried_to_the_next_frame()
    {
        var accumulator = new TickAccumulator();

        Assert.Equal(0, accumulator.Consume(0.01, GameSpeed.Normal).Ticks);
        Assert.Equal(1, accumulator.Consume(0.01, GameSpeed.Normal).Ticks);
    }

    [Fact]
    public void A_second_sliced_into_many_frames_runs_the_same_ticks_as_one_frame()
    {
        Assert.Equal(60, TicksOver(new TickAccumulator(), GameSpeed.Normal, 1.0, 1));
        Assert.Equal(60, TicksOver(new TickAccumulator(), GameSpeed.Normal, 0.01, 100));
        Assert.Equal(60, TicksOver(new TickAccumulator(), GameSpeed.Normal, 0.5, 2));
    }

    [Fact]
    public void A_changed_speed_applies_from_the_next_frame()
    {
        var accumulator = new TickAccumulator();

        Assert.Equal(60, accumulator.Consume(1.0, GameSpeed.Normal).Ticks);
        Assert.Equal(240, accumulator.Consume(1.0, GameSpeed.Fastest).Ticks);
        Assert.Equal(0, accumulator.Consume(1.0, GameSpeed.Paused).Ticks);
    }

    [Fact]
    public void A_frame_exactly_at_the_cap_drops_nothing()
    {
        var batch = new TickAccumulator().Consume(1.0, GameSpeed.Fastest);

        Assert.Equal(SimulationPace.MaxTicksPerFrame, batch.Ticks);
        Assert.Equal(0, batch.Dropped);
        Assert.Equal(4.0, batch.EffectiveSpeed, precision: 9);
    }

    [Fact]
    public void A_long_hitch_runs_only_the_capped_ticks_and_reports_the_rest_as_dropped()
    {
        var batch = new TickAccumulator().Consume(10.0, GameSpeed.Fastest);

        Assert.Equal(SimulationPace.MaxTicksPerFrame, batch.Ticks);
        Assert.Equal(2_400 - SimulationPace.MaxTicksPerFrame, batch.Dropped);
    }

    [Fact]
    public void A_hitch_reports_the_speed_actually_achieved()
    {
        var batch = new TickAccumulator().Consume(10.0, GameSpeed.Fastest);

        Assert.Equal(0.4, batch.EffectiveSpeed, precision: 9);
    }

    [Fact]
    public void Dropped_time_is_not_owed_to_later_frames()
    {
        var accumulator = new TickAccumulator();

        accumulator.Consume(10.0, GameSpeed.Fastest);

        Assert.Equal(0, accumulator.Consume(0.0, GameSpeed.Fastest).Ticks);
    }

    [Theory]
    [InlineData(GameSpeed.Normal)]
    [InlineData(GameSpeed.Fast)]
    [InlineData(GameSpeed.Fastest)]
    public void The_effective_speed_is_the_chosen_speed_when_nothing_is_dropped(GameSpeed speed)
    {
        var batch = new TickAccumulator().Consume(0.5, speed);

        Assert.Equal((double)(int)speed, batch.EffectiveSpeed, precision: 9);
    }

    [Fact]
    public void A_zero_length_frame_reports_no_speed()
    {
        var batch = new TickAccumulator().Consume(0.0, GameSpeed.Normal);

        Assert.Equal(0, batch.Ticks);
        Assert.Equal(0.0, batch.EffectiveSpeed);
    }

    [Fact]
    public void A_negative_frame_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickAccumulator().Consume(-0.1, GameSpeed.Normal));
    }

    [Fact]
    public void A_not_a_number_frame_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickAccumulator().Consume(double.NaN, GameSpeed.Normal));
    }

    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void An_infinite_frame_is_refused(double frame)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickAccumulator().Consume(frame, GameSpeed.Fastest));
    }

    [Theory]
    [InlineData(1e7)]
    [InlineData(1e12)]
    [InlineData(1e15)]
    public void An_absurdly_long_frame_runs_the_capped_ticks_and_leaves_the_accumulator_working(double frame)
    {
        var accumulator = new TickAccumulator();

        var hitch = accumulator.Consume(frame, GameSpeed.Fastest);
        var next = accumulator.Consume(1.0, GameSpeed.Normal);

        Assert.Equal(SimulationPace.MaxTicksPerFrame, hitch.Ticks);
        Assert.True(hitch.Dropped > 0);
        Assert.Equal(60, next.Ticks);
        Assert.Equal(0, next.Dropped);
    }

    [Fact]
    public void A_game_day_takes_twenty_four_real_minutes_at_normal_speed()
    {
        var ticks = TicksOver(new TickAccumulator(), GameSpeed.Normal, 1.0, 24 * 60);

        Assert.Equal(SimulationDay.Length.TotalSeconds, ticks * SimulationPace.TickLength.TotalSeconds);
    }

    [Fact]
    public void A_game_day_takes_six_real_minutes_at_the_fastest_speed()
    {
        var ticks = TicksOver(new TickAccumulator(), GameSpeed.Fastest, 1.0, 6 * 60);

        Assert.Equal(SimulationDay.Length.TotalSeconds, ticks * SimulationPace.TickLength.TotalSeconds);
    }

    [Fact]
    public void The_step_cap_is_one_real_second_at_the_fastest_speed()
    {
        Assert.Equal(60 * (int)GameSpeed.Fastest, SimulationPace.MaxTicksPerFrame);
    }
}
