using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class WakeSeparationTableTests
{
    private static readonly AircraftSizeClass[] _allClasses = Enum.GetValues<AircraftSizeClass>();

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    public static TheoryData<AircraftSizeClass, AircraftSizeClass> EveryPair()
    {
        var pairs = new TheoryData<AircraftSizeClass, AircraftSizeClass>();

        foreach (var leader in _allClasses)
        {
            foreach (var follower in _allClasses)
            {
                pairs.Add(leader, follower);
            }
        }

        return pairs;
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Every_pair_needs_a_positive_gap(AircraftSizeClass leader, AircraftSizeClass follower) =>
        Assert.True(WakeSeparationTable.MinimumGap(leader, follower) > SimulationTime.Zero);

    [Theory]
    [InlineData(AircraftSizeClass.Medium, AircraftSizeClass.Medium)]
    [InlineData(AircraftSizeClass.Light, AircraftSizeClass.Heavy)]
    [InlineData(AircraftSizeClass.Medium, AircraftSizeClass.Super)]
    [InlineData(AircraftSizeClass.Super, AircraftSizeClass.Super)]
    public void Following_an_aircraft_of_the_same_or_lighter_class_needs_the_baseline_gap(
        AircraftSizeClass leader,
        AircraftSizeClass follower) =>
        Assert.Equal(Seconds(60), WakeSeparationTable.MinimumGap(leader, follower));

    [Theory]
    [InlineData(AircraftSizeClass.Super, AircraftSizeClass.Heavy, 120)]
    [InlineData(AircraftSizeClass.Super, AircraftSizeClass.Medium, 180)]
    [InlineData(AircraftSizeClass.Super, AircraftSizeClass.Light, 180)]
    [InlineData(AircraftSizeClass.Heavy, AircraftSizeClass.Medium, 120)]
    [InlineData(AircraftSizeClass.Heavy, AircraftSizeClass.Light, 120)]
    [InlineData(AircraftSizeClass.Medium, AircraftSizeClass.Light, 120)]
    public void A_lighter_aircraft_behind_a_heavier_one_needs_the_wake_gap(
        AircraftSizeClass leader,
        AircraftSizeClass follower,
        double expectedSeconds) =>
        Assert.Equal(Seconds(expectedSeconds), WakeSeparationTable.MinimumGap(leader, follower));

    [Fact]
    public void A_heavy_followed_by_a_light_costs_more_than_the_reverse() =>
        Assert.True(
            WakeSeparationTable.MinimumGap(AircraftSizeClass.Heavy, AircraftSizeClass.Light) >
            WakeSeparationTable.MinimumGap(AircraftSizeClass.Light, AircraftSizeClass.Heavy));
}
