using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Reputation;

namespace SushiAirportManager.Core.Tests;

public sealed class BuildUnlocksTests
{
    [Theory]
    [InlineData(AircraftSizeClass.Light, 0)]
    [InlineData(AircraftSizeClass.Medium, 0)]
    [InlineData(AircraftSizeClass.Heavy, 5_500)]
    [InlineData(AircraftSizeClass.Super, 7_000)]
    public void The_default_reputation_needed_for_a_gate_rises_with_its_size(AircraftSizeClass size, int expected) =>
        Assert.Equal(expected, BuildUnlocks.Default.GateRequirementFor(size));

    [Fact]
    public void The_default_taxiway_is_open_from_the_start() =>
        Assert.Equal(0, BuildUnlocks.Default.Taxiway);

    [Fact]
    public void A_bigger_gate_never_needs_less_reputation_than_a_smaller_one()
    {
        var sizes = Enum.GetValues<AircraftSizeClass>().OrderBy(size => size).ToList();

        var requirements = sizes.Select(BuildUnlocks.Default.GateRequirementFor).ToList();

        Assert.Equal([.. requirements.Order()], requirements);
    }

    [Fact]
    public void Every_requirement_can_be_reached_on_the_reputation_scale()
    {
        var all = Enum.GetValues<AircraftSizeClass>().Select(BuildUnlocks.Default.GateRequirementFor).Append(BuildUnlocks.Default.Taxiway);

        Assert.All(all, requirement => Assert.InRange(requirement, 0, ReputationRules.Max));
    }

    [Fact]
    public void An_unknown_size_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BuildUnlocks.Default.GateRequirementFor((AircraftSizeClass)99));

    [Fact]
    public void The_three_backgrounds_use_the_default_unlocks_for_now()
    {
        Assert.Equal(BuildUnlocks.Default, FinanceRules.DecliningAirportHeir.Unlocks);
        Assert.Equal(BuildUnlocks.Default, FinanceRules.NewCeo.Unlocks);
        Assert.Equal(BuildUnlocks.Default, FinanceRules.FunctioningAirportHeir.Unlocks);
    }

    [Fact]
    public void The_unlocks_can_differ_per_set_of_rules()
    {
        var stricter = FinanceRules.NewCeo with { Unlocks = BuildUnlocks.Default with { Heavy = 8_000 } };

        Assert.Equal(8_000, stricter.Unlocks.GateRequirementFor(AircraftSizeClass.Heavy));
        Assert.Equal(5_500, FinanceRules.NewCeo.Unlocks.GateRequirementFor(AircraftSizeClass.Heavy));
    }
}
