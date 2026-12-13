using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class SlotDraftTests
{
    [Fact]
    public void A_slot_becomes_a_draft_with_its_times_as_text()
    {
        var slot = new TimetableSlot(
            new SlotId(7),
            new AirlineId(3),
            AircraftSizeClass.Heavy,
            new GateId(3),
            SimulationTime.FromSeconds((6 * 3_600) + (30 * 60)),
            SimulationTime.FromSeconds((25 * 3_600) + (5 * 60)));

        var draft = SlotDraft.Of(slot);

        Assert.Equal(new SlotDraft(new SlotId(7), new AirlineId(3), AircraftSizeClass.Heavy, new GateId(3), "06:30", "25:05"), draft);
    }

    [Fact]
    public void The_morning_rush_survives_a_round_trip_through_its_own_drafts()
    {
        var rush = SampleTimetables.MorningRush();

        var report = TimetableDraftChecker.Check([.. rush.Slots.Select(SlotDraft.Of)], rush.Airfield);

        Assert.True(report.CanApply);
        Assert.Equal(rush.Slots, report.Timetable!.Slots);
    }
}
