using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Core.Tests;

public sealed class SpeedTextTests
{
    private static TickBatch Kept(double effective) => new(60, 0, effective);

    private static TickBatch Dropped(double effective) => new(240, 1_000, effective);

    [Fact]
    public void A_paused_game_says_paused_whatever_the_last_frame_did()
    {
        Assert.Equal("paused", SpeedText.Describe(GameSpeed.Paused, Kept(0)));
        Assert.Equal("paused", SpeedText.Describe(GameSpeed.Paused, Dropped(2.6)));
    }

    [Theory]
    [InlineData(GameSpeed.Normal, "1x")]
    [InlineData(GameSpeed.Fast, "2x")]
    [InlineData(GameSpeed.Fastest, "4x")]
    public void A_running_game_names_its_speed(GameSpeed speed, string expected)
    {
        Assert.Equal(expected, SpeedText.Describe(speed, Kept((int)speed)));
    }

    [Fact]
    public void A_frame_that_jitters_without_dropping_ticks_still_shows_the_chosen_speed()
    {
        Assert.Equal("2x", SpeedText.Describe(GameSpeed.Fast, Kept(1.97)));
    }

    [Fact]
    public void A_frame_that_dropped_ticks_says_how_fast_it_really_ran()
    {
        Assert.Equal("4x (running at 2.6x)", SpeedText.Describe(GameSpeed.Fastest, Dropped(2.64)));
        Assert.Equal("4x (running at 2.7x)", SpeedText.Describe(GameSpeed.Fastest, Dropped(2.66)));
    }

    [Theory]
    [InlineData(GameSpeed.Paused)]
    [InlineData(GameSpeed.Normal)]
    [InlineData(GameSpeed.Fast)]
    [InlineData(GameSpeed.Fastest)]
    public void A_bankrupt_airport_says_stopped_whatever_the_chosen_speed(GameSpeed speed)
    {
        Assert.Equal("stopped (bankrupt)", SpeedText.Describe(speed, Kept(0), isBankrupt: true));
    }

    [Fact]
    public void A_solvent_airport_reads_the_same_with_the_flag_spelled_out()
    {
        Assert.Equal(SpeedText.Describe(GameSpeed.Fast, Kept(2)), SpeedText.Describe(GameSpeed.Fast, Kept(2), isBankrupt: false));
        Assert.Equal("paused", SpeedText.Describe(GameSpeed.Paused, Kept(0), isBankrupt: false));
    }

    [Fact]
    public void An_unknown_speed_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SpeedText.Describe((GameSpeed)3, Kept(3)));
    }
}
