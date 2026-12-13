using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FlightLuckTests
{
    private const ulong Seed = 2026;

    private static Flight FlightOf(int id, AircraftSizeClass size = AircraftSizeClass.Medium) =>
        new(new FlightId(id), new AirlineId(1), size, new GateId(1), SimulationTime.Zero, SimulationTime.Zero);

    private static IEnumerable<FlightLuck> LuckOfMany(int count, AircraftSizeClass size = AircraftSizeClass.Medium) =>
        Enumerable.Range(1, count).Select(id => FlightLuck.Draw(DayRules.Default, Seed, FlightOf(id, size)));

    [Theory]
    [InlineData(AircraftSizeClass.Light)]
    [InlineData(AircraftSizeClass.Medium)]
    [InlineData(AircraftSizeClass.Heavy)]
    [InlineData(AircraftSizeClass.Super)]
    public void Calm_rules_give_no_lateness_and_the_planning_turnaround(AircraftSizeClass size)
    {
        var luck = FlightLuck.Draw(DayRules.Calm, Seed, FlightOf(1, size));

        Assert.Equal(SimulationTime.Zero, luck.InboundLateness);
        Assert.Equal(Turnaround.MinimumFor(size), luck.ActualTurnaround);
    }

    [Fact]
    public void Default_lateness_stays_within_an_hour()
    {
        Assert.All(LuckOfMany(500), luck => Assert.InRange(luck.InboundLateness.TotalSeconds, 0, 3_600));
    }

    [Fact]
    public void Default_turnaround_stays_between_90_and_160_percent_of_the_planning_minimum()
    {
        var minimum = Turnaround.MinimumFor(AircraftSizeClass.Medium).TotalSeconds;

        Assert.All(
            LuckOfMany(500),
            luck => Assert.InRange(luck.ActualTurnaround.TotalSeconds, minimum * 0.9, minimum * 1.6));
    }

    [Fact]
    public void About_four_in_ten_inbound_flights_are_late()
    {
        var lateShare = LuckOfMany(4_000).Count(luck => luck.InboundLateness > SimulationTime.Zero) / 4_000.0;

        Assert.InRange(lateShare, 0.37, 0.43);
    }

    [Fact]
    public void An_average_medium_turnaround_matches_the_observed_52_minutes()
    {
        var meanMinutes = LuckOfMany(4_000).Average(luck => luck.ActualTurnaround.TotalSeconds) / 60;

        Assert.InRange(meanMinutes, 51, 53.5);
    }

    [Fact]
    public void The_same_seed_and_flight_give_the_same_luck() =>
        Assert.Equal(
            FlightLuck.Draw(DayRules.Default, Seed, FlightOf(5)),
            FlightLuck.Draw(DayRules.Default, Seed, FlightOf(5)));

    [Fact]
    public void A_flights_luck_does_not_depend_on_which_other_flights_exist()
    {
        var alone = FlightLuck.Draw(DayRules.Default, Seed, FlightOf(5));

        _ = LuckOfMany(20).ToList();
        var afterOthers = FlightLuck.Draw(DayRules.Default, Seed, FlightOf(5));

        Assert.Equal(alone, afterOthers);
    }

    [Fact]
    public void Different_flights_get_different_luck() =>
        Assert.True(LuckOfMany(20).Distinct().Count() > 1);

    [Fact]
    public void A_different_day_seed_gives_a_different_day()
    {
        var first = Enumerable.Range(1, 20).Select(id => FlightLuck.Draw(DayRules.Default, 1, FlightOf(id)));
        var second = Enumerable.Range(1, 20).Select(id => FlightLuck.Draw(DayRules.Default, 2, FlightOf(id)));

        Assert.NotEqual(first, second);
    }
}
