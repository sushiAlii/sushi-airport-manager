using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TimetableAirfieldTests
{
    private static readonly SiteId _firstGate = new(1);

    private static Airfield Grown() => SampleAirfields.Prototype().With(_firstGate, AircraftSizeClass.Medium).Value;

    private static TimetableSlot SlotOnTheNewGate() =>
        new(
            new SlotId(900),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(5),
            SimulationTime.FromSeconds(10 * 3_600),
            SimulationTime.FromSeconds(11 * 3_600));

    [Fact]
    public void Moving_a_timetable_to_a_grown_airfield_keeps_every_slot()
    {
        var timetable = SampleTimetables.MorningRush();
        var grown = Grown();

        var moved = timetable.WithAirfield(grown);

        Assert.True(moved.IsSuccess);
        Assert.Same(grown, moved.Value.Airfield);
        Assert.Equal(timetable.Slots, moved.Value.Slots);
    }

    [Fact]
    public void The_timetable_it_came_from_is_left_alone()
    {
        var timetable = SampleTimetables.MorningRush();
        var original = timetable.Airfield;

        timetable.WithAirfield(Grown());

        Assert.Same(original, timetable.Airfield);
    }

    [Fact]
    public void An_airfield_without_the_gates_the_slots_use_is_refused()
    {
        var moved = SampleTimetables.MorningRush().WithAirfield(TestAirfields.ManyGates(1));

        Assert.False(moved.IsSuccess);
        Assert.NotEmpty(moved.Error);
    }

    [Fact]
    public void A_slot_on_a_gate_that_is_not_built_yet_is_refused_until_the_timetable_moves()
    {
        var timetable = SampleTimetables.MorningRush();

        Assert.False(timetable.WithSlot(SlotOnTheNewGate()).IsSuccess);
        Assert.True(timetable.WithAirfield(Grown()).Value.WithSlot(SlotOnTheNewGate()).IsSuccess);
    }
}
