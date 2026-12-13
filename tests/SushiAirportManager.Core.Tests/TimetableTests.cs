using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TimetableTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static SimulationTime At(int hour, int minute = 0) => SimulationTime.FromSeconds((hour * 3_600) + (minute * 60));

    private static TimetableSlot Slot(
        int id,
        int gate,
        int arrivalHour,
        int departureHour,
        AircraftSizeClass size = AircraftSizeClass.Medium,
        int airline = 1) =>
        new(new SlotId(id), new AirlineId(airline), size, new GateId(gate), At(arrivalHour), At(departureHour));

    private static Timetable Valid(params TimetableSlot[] slots) => Timetable.Create(slots, _airfield).Value;

    [Fact]
    public void An_empty_timetable_is_valid_and_has_no_flights()
    {
        var timetable = Valid();

        Assert.Empty(timetable.Slots);
        Assert.Empty(timetable.FlightsOnDay(new SimulationDay(0)));
    }

    [Fact]
    public void Slots_are_kept_in_arrival_order()
    {
        var timetable = Valid(Slot(3, 1, 14, 15), Slot(1, 2, 6, 7), Slot(2, 1, 9, 10));

        Assert.Equal([new SlotId(1), new SlotId(2), new SlotId(3)], timetable.Slots.Select(slot => slot.Id));
    }

    [Fact]
    public void A_slot_becomes_a_dated_flight_on_day_zero_with_its_slot_number()
    {
        var timetable = Valid(Slot(5, 3, 8, 10, AircraftSizeClass.Heavy, airline: 3));

        var flight = timetable.FlightsOnDay(new SimulationDay(0)).Single();

        Assert.Equal(new Flight(new FlightId(5), new AirlineId(3), AircraftSizeClass.Heavy, new GateId(3), At(8), At(10)), flight);
    }

    [Fact]
    public void The_same_slot_on_a_later_day_is_a_flight_shifted_by_whole_days()
    {
        var timetable = Valid(Slot(5, 2, 8, 9));

        var flight = timetable.FlightsOnDay(new SimulationDay(3)).Single();

        Assert.Equal(new FlightId(3005), flight.Id);
        Assert.Equal(At(72 + 8), flight.Arrival);
        Assert.Equal(At(72 + 9), flight.Departure);
    }

    [Fact]
    public void An_overnight_stay_departs_on_the_following_day()
    {
        var timetable = Valid(Slot(1, 1, 22, 26));

        var flight = timetable.FlightsOnDay(new SimulationDay(2)).Single();

        Assert.Equal(At(48 + 22), flight.Arrival);
        Assert.Equal(At(48 + 26), flight.Departure);
        Assert.Equal(new SimulationDay(3), SimulationDay.Of(flight.Departure));
    }

    [Fact]
    public void A_days_flights_are_in_arrival_order()
    {
        var timetable = Valid(Slot(3, 1, 14, 15), Slot(1, 2, 6, 7), Slot(2, 1, 9, 10));

        var arrivals = timetable.FlightsOnDay(new SimulationDay(1)).Select(flight => flight.Arrival).ToList();

        Assert.Equal(arrivals.Order().ToList(), arrivals);
    }

    [Fact]
    public void Adding_a_slot_returns_a_new_timetable_and_leaves_the_old_one()
    {
        var original = Valid(Slot(1, 1, 6, 7));

        var extended = original.WithSlot(Slot(2, 2, 8, 9)).Value;

        Assert.Single(original.Slots);
        Assert.Equal(2, extended.Slots.Count);
    }

    [Fact]
    public void Adding_a_slot_with_an_existing_number_replaces_it()
    {
        var original = Valid(Slot(1, 1, 6, 7));

        var changed = original.WithSlot(Slot(1, 2, 10, 11)).Value;

        var slot = Assert.Single(changed.Slots);
        Assert.Equal(new GateId(2), slot.Gate);
    }

    [Fact]
    public void Adding_a_conflicting_slot_fails_and_leaves_the_timetable_alone()
    {
        var original = Valid(Slot(1, 1, 6, 8));

        var result = original.WithSlot(Slot(2, 1, 7, 9));

        Assert.False(result.IsSuccess);
        Assert.Single(original.Slots);
    }

    [Fact]
    public void Removing_a_slot_keeps_the_others()
    {
        var original = Valid(Slot(1, 1, 6, 7), Slot(2, 2, 8, 9));

        var trimmed = original.WithoutSlot(new SlotId(1));

        Assert.Equal([new SlotId(2)], trimmed.Slots.Select(slot => slot.Id));
        Assert.Equal(2, original.Slots.Count);
    }
}
