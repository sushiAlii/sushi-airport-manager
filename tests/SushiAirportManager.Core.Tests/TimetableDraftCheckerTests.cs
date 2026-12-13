using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TimetableDraftCheckerTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static SlotDraft Draft(int id, AircraftSizeClass size, int gate, string arrival, string departure) =>
        new(new SlotId(id), new AirlineId(1), size, new GateId(gate), arrival, departure);

    private static TimetableDraftReport Check(params SlotDraft[] drafts) => TimetableDraftChecker.Check(drafts, _airfield);

    [Fact]
    public void Valid_drafts_become_a_timetable_with_no_messages()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "06:00", "07:00"),
            Draft(2, AircraftSizeClass.Heavy, 3, "06:00", "08:00"));

        Assert.True(report.CanApply);
        Assert.Equal(2, report.Timetable!.Slots.Count);
        Assert.False(report.HasMessages);
        Assert.Empty(report.MessagesFor(new SlotId(1)));
    }

    [Fact]
    public void The_morning_rush_survives_a_round_trip_through_drafts()
    {
        var rush = SampleTimetables.MorningRush();
        var drafts = rush.Slots.Select(slot => new SlotDraft(
            slot.Id,
            slot.Airline,
            slot.Size,
            slot.Gate,
            ClockTimes.Format(slot.Arrival),
            ClockTimes.Format(slot.Departure)));

        var report = TimetableDraftChecker.Check([.. drafts], rush.Airfield);

        Assert.True(report.CanApply);
        Assert.Equal(rush.Slots, report.Timetable!.Slots);
    }

    [Fact]
    public void An_empty_timetable_can_be_applied()
    {
        var report = Check();

        Assert.True(report.CanApply);
        Assert.Empty(report.Timetable!.Slots);
        Assert.False(report.HasMessages);
    }

    [Fact]
    public void An_arrival_that_is_not_a_time_is_reported_for_that_slot_and_nothing_applies()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "6am", "07:00"),
            Draft(2, AircraftSizeClass.Medium, 2, "06:00", "07:00"));

        Assert.False(report.CanApply);
        Assert.Null(report.Timetable);
        Assert.Equal(["Slot 1 arrival must be a time like 06:30."], report.MessagesFor(new SlotId(1)));
        Assert.Empty(report.MessagesFor(new SlotId(2)));
    }

    [Fact]
    public void Minutes_out_of_range_are_reported_per_field_and_every_bad_field_is_listed()
    {
        var report = Check(Draft(2, AircraftSizeClass.Medium, 1, "06:75", "xx"));

        Assert.Equal(
            ["Slot 2 arrival minutes must be 00 to 59.", "Slot 2 departure must be a time like 06:30."],
            report.MessagesFor(new SlotId(2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_000)]
    public void A_slot_number_outside_1_to_999_is_refused(int number)
    {
        var report = Check(Draft(number, AircraftSizeClass.Medium, 1, "06:00", "07:00"));

        Assert.False(report.CanApply);
        Assert.Equal([$"Slot {number} must be numbered 1 to 999."], report.MessagesFor(new SlotId(number)));
    }

    [Fact]
    public void An_arrival_after_midnight_is_refused_because_the_slot_repeats_every_day()
    {
        var report = Check(Draft(3, AircraftSizeClass.Medium, 1, "24:00", "25:30"));

        Assert.False(report.CanApply);
        Assert.Equal(["Slot 3 must arrive between 00:00 and 23:59."], report.MessagesFor(new SlotId(3)));
    }

    [Fact]
    public void A_departure_after_midnight_is_fine_when_nothing_else_needs_the_gate()
    {
        var report = Check(Draft(1, AircraftSizeClass.Medium, 1, "23:00", "25:30"));

        Assert.True(report.CanApply);
    }

    [Fact]
    public void An_aircraft_too_big_for_its_gate_is_reported_for_that_slot()
    {
        var report = Check(Draft(1, AircraftSizeClass.Heavy, 1, "06:00", "08:00"));

        Assert.False(report.CanApply);
        Assert.Equal(["Flight 1 is Heavy but gate A1 takes at most Medium."], report.MessagesFor(new SlotId(1)));
    }

    [Fact]
    public void Two_slots_on_the_same_gate_at_the_same_time_are_both_flagged()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "06:00", "07:00"),
            Draft(2, AircraftSizeClass.Medium, 1, "06:30", "07:30"),
            Draft(3, AircraftSizeClass.Medium, 2, "06:30", "07:30"));

        Assert.False(report.CanApply);
        Assert.Equal(["Flights 1 and 2 overlap at gate A1."], report.MessagesFor(new SlotId(1)));
        Assert.Equal(["Flights 1 and 2 overlap at gate A1."], report.MessagesFor(new SlotId(2)));
        Assert.Empty(report.MessagesFor(new SlotId(3)));
    }

    [Fact]
    public void A_late_slot_that_runs_into_the_next_days_first_slot_at_the_same_gate_flags_both()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "23:00", "25:30"),
            Draft(2, AircraftSizeClass.Medium, 1, "01:00", "03:00"));

        Assert.False(report.CanApply);
        Assert.NotEmpty(report.MessagesFor(new SlotId(1)));
        Assert.NotEmpty(report.MessagesFor(new SlotId(2)));
    }

    [Fact]
    public void A_time_that_does_not_parse_hides_the_conflict_messages_until_it_is_fixed()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "06:00", "07:00"),
            Draft(2, AircraftSizeClass.Medium, 1, "06:30", "07:30"),
            Draft(3, AircraftSizeClass.Medium, 2, "bad", "07:30"));

        Assert.Empty(report.MessagesFor(new SlotId(1)));
        Assert.Single(report.MessagesFor(new SlotId(3)));
    }
}
