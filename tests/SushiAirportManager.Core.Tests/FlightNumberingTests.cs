using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FlightNumberingTests
{
    [Fact]
    public void A_flight_on_day_zero_has_its_slot_number() =>
        Assert.Equal(new FlightId(5), FlightNumbering.For(new SimulationDay(0), new SlotId(5)));

    [Fact]
    public void A_flight_number_reads_as_day_then_slot() =>
        Assert.Equal(new FlightId(3005), FlightNumbering.For(new SimulationDay(3), new SlotId(5)));

    [Fact]
    public void The_slot_is_recovered_from_the_flight_number() =>
        Assert.Equal(new SlotId(5), FlightNumbering.SlotOf(new FlightId(3005)));

    [Fact]
    public void The_day_is_recovered_from_the_flight_number() =>
        Assert.Equal(new SimulationDay(3), FlightNumbering.DayOf(new FlightId(3005)));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, 999)]
    [InlineData(1, 1)]
    [InlineData(7, 500)]
    [InlineData(2_000, 999)]
    public void A_day_and_slot_round_trip_through_the_flight_number(int day, int slot)
    {
        var id = FlightNumbering.For(new SimulationDay(day), new SlotId(slot));

        Assert.Equal(new SimulationDay(day), FlightNumbering.DayOf(id));
        Assert.Equal(new SlotId(slot), FlightNumbering.SlotOf(id));
    }

    [Fact]
    public void Different_days_and_slots_never_share_a_flight_number()
    {
        var numbers = Enumerable.Range(0, 30)
            .SelectMany(day => Enumerable.Range(1, 999).Select(slot => FlightNumbering.For(new SimulationDay(day), new SlotId(slot))))
            .ToList();

        Assert.Equal(numbers.Count, numbers.Distinct().Count());
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(999, true)]
    [InlineData(0, false)]
    [InlineData(1_000, false)]
    [InlineData(-3, false)]
    public void Only_slot_numbers_one_to_nine_hundred_ninety_nine_are_valid(int slot, bool expected) =>
        Assert.Equal(expected, FlightNumbering.IsValid(new SlotId(slot)));
}
