using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ScoringRulesOnTimeTests
{
    [Fact]
    public void A_missing_delay_is_not_on_time()
    {
        Assert.False(ScoringRules.Default.IsOnTime(null));
    }

    [Fact]
    public void No_delay_is_on_time()
    {
        Assert.True(ScoringRules.Default.IsOnTime(SimulationTime.Zero));
    }

    [Fact]
    public void A_delay_just_under_the_threshold_is_on_time()
    {
        Assert.True(ScoringRules.Default.IsOnTime(SimulationTime.FromSeconds(899.999)));
    }

    [Fact]
    public void A_delay_exactly_at_the_threshold_is_late()
    {
        Assert.False(ScoringRules.Default.IsOnTime(SimulationTime.FromSeconds(900)));
    }

    [Fact]
    public void The_threshold_comes_from_the_rules()
    {
        var strict = ScoringRules.Default with { OnTimeThreshold = SimulationTime.FromSeconds(60) };

        Assert.False(strict.IsOnTime(SimulationTime.FromSeconds(60)));
        Assert.True(strict.IsOnTime(SimulationTime.FromSeconds(59)));
    }
}
