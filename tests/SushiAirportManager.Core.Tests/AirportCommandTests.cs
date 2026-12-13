using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirportCommandTests
{
    private const int NineOClockFrames = 9 * 60;

    private static ReplaceTimetable Without(AirportSimulation airport, int slot) =>
        new(airport.Timetable.WithoutSlot(new SlotId(slot)));

    private static bool IsSlot(FlightMilestone milestone, int slot) =>
        FlightNumbering.SlotOf(milestone.Flight) == new SlotId(slot);

    private static IEnumerable<FlightMilestone> OfFlight(AirportSimulation airport, int flight) =>
        airport.Milestones.Where(milestone => milestone.Flight == new FlightId(flight));

    [Fact]
    public void A_submitted_command_waits_for_the_next_advance()
    {
        var airport = TestAirports.Rush();

        var receipt = airport.Submit(Without(airport, 12));

        Assert.True(receipt.IsSuccess);
        Assert.Equal(1, receipt.Value.Sequence);
        Assert.Equal(1, airport.PendingCommandCount);
        Assert.Empty(airport.CommandLog);
    }

    [Fact]
    public void Submitting_changes_nothing_in_the_world_until_the_command_applies()
    {
        var airport = TestAirports.Rush();
        var original = airport.Timetable;

        airport.Submit(Without(airport, 12));

        Assert.Same(original, airport.Timetable);
        Assert.Equal(SimulationTime.Zero, airport.Now);
    }

    [Fact]
    public void A_command_is_applied_at_the_start_of_the_next_advance_before_any_tick_runs()
    {
        var airport = TestAirports.Rush();
        var original = airport.Timetable;

        airport.Submit(Without(airport, 12));
        airport.Advance(1.0);

        var applied = Assert.Single(airport.CommandLog);
        Assert.Equal(0, applied.Tick);
        Assert.Equal(0, airport.PendingCommandCount);
        Assert.NotSame(original, airport.Timetable);
        Assert.Equal(60, airport.Tick);
    }

    [Fact]
    public void A_later_command_is_logged_at_the_tick_it_was_applied()
    {
        var airport = TestAirports.Rush();

        airport.Advance(1.0);
        airport.Submit(Without(airport, 12));
        airport.Advance(1.0);

        Assert.Equal(60, Assert.Single(airport.CommandLog).Tick);
    }

    [Fact]
    public void Commands_apply_in_submission_order()
    {
        var airport = TestAirports.Rush();
        var first = Without(airport, 12);
        var second = Without(airport, 11);

        var firstReceipt = airport.Submit(first).Value;
        var secondReceipt = airport.Submit(second).Value;
        airport.Advance(1.0);

        Assert.Equal([firstReceipt, secondReceipt], airport.CommandLog.Select(applied => applied.Receipt));
        Assert.Equal([first, second], airport.CommandLog.Select(applied => applied.Command));
        Assert.Same(second.Timetable, airport.Timetable);
    }

    [Fact]
    public void A_command_applies_while_paused_without_moving_time()
    {
        var airport = TestAirports.Rush();
        airport.Speed = GameSpeed.Paused;

        airport.Submit(Without(airport, 12));
        airport.Advance(1.0);

        Assert.Single(airport.CommandLog);
        Assert.Equal(SimulationTime.Zero, airport.Now);
        Assert.Equal(0, airport.Tick);
    }

    [Fact]
    public void Commands_can_be_applied_without_advancing_at_all()
    {
        var airport = TestAirports.Rush();

        airport.Submit(Without(airport, 12));
        airport.ApplyCommands();

        Assert.Single(airport.CommandLog);
        Assert.Equal(0, airport.Tick);
        Assert.Equal(0, airport.PendingCommandCount);
    }

    [Fact]
    public void A_timetable_for_another_airfield_is_rejected_and_changes_nothing()
    {
        var airport = TestAirports.Rush();
        var original = airport.Timetable;

        var result = airport.Submit(new ReplaceTimetable(SampleTimetables.MorningRush()));

        Assert.False(result.IsSuccess);
        Assert.IsType<AirfieldMismatch>(result.Error);
        Assert.Equal(0, airport.PendingCommandCount);
        Assert.Same(original, airport.Timetable);
    }

    [Fact]
    public void A_rejected_command_does_not_use_up_a_sequence_number()
    {
        var airport = TestAirports.Rush();

        airport.Submit(new ReplaceTimetable(SampleTimetables.MorningRush()));
        var receipt = airport.Submit(Without(airport, 12));

        Assert.Equal(1, receipt.Value.Sequence);
    }

    [Fact]
    public void A_missing_command_is_refused()
    {
        var airport = TestAirports.Rush();

        Assert.Throws<ArgumentNullException>(() => airport.Submit(null!));
    }

    [Fact]
    public void Removing_a_slot_removes_its_flights_that_have_not_begun_including_later_days()
    {
        var airport = TestAirports.Rush();

        TestAirports.RunFor(airport, NineOClockFrames);
        airport.Submit(Without(airport, 12));
        TestAirports.RunFor(airport, 2 * 24 * 60);

        Assert.DoesNotContain(airport.Milestones, milestone => IsSlot(milestone, 12));
        Assert.Contains(airport.Milestones, milestone => IsSlot(milestone, 11) && milestone.Kind == MilestoneKind.TookOff);
    }

    [Fact]
    public void A_flight_already_inbound_finishes_as_planned_when_its_slot_is_removed()
    {
        var airport = TestAirports.Rush();

        TestAirports.RunFor(airport, 359);
        airport.Submit(Without(airport, 1));
        TestAirports.RunFor(airport, 2 * 24 * 60);

        Assert.Contains(OfFlight(airport, 1), milestone => milestone.Kind == MilestoneKind.TookOff);
        Assert.Empty(OfFlight(airport, 1_001));
    }

    [Fact]
    public void An_edit_changes_only_the_future()
    {
        var unedited = TestAirports.Rush(calm: false);
        var edited = TestAirports.Rush(calm: false);

        TestAirports.RunFor(unedited, NineOClockFrames);
        TestAirports.RunFor(edited, NineOClockFrames);
        edited.Submit(Without(edited, 12));
        TestAirports.RunFor(unedited, 40 * 60);
        TestAirports.RunFor(edited, 40 * 60);

        var firstAffected = unedited.Milestones.First(milestone => IsSlot(milestone, 12)).At;

        Assert.Equal(
            unedited.Milestones.Where(milestone => milestone.At < firstAffected).ToList(),
            edited.Milestones.Where(milestone => milestone.At < firstAffected).ToList());
        Assert.DoesNotContain(edited.Milestones, milestone => IsSlot(milestone, 12));
    }

    [Fact]
    public void Removing_a_flight_can_move_the_flights_that_shared_the_runway_with_it()
    {
        var unedited = TestAirports.Rush(calm: false);
        var edited = TestAirports.Rush(calm: false);

        TestAirports.RunFor(unedited, NineOClockFrames);
        TestAirports.RunFor(edited, NineOClockFrames);
        edited.Submit(Without(edited, 12));
        TestAirports.RunFor(unedited, 5 * 60);
        TestAirports.RunFor(edited, 5 * 60);

        Assert.NotEqual(
            unedited.Milestones.Where(milestone => !IsSlot(milestone, 12)).ToList(),
            edited.Milestones.Where(milestone => !IsSlot(milestone, 12)).ToList());
    }

    [Fact]
    public void An_edited_flight_keeps_its_random_draws()
    {
        var unedited = TestAirports.Rush(calm: false);
        var edited = TestAirports.Rush(calm: false);
        var slot = edited.Timetable.Slots.Single(candidate => candidate.Id == new SlotId(12));
        var later = slot with { Departure = slot.Departure.Plus(SimulationTime.FromSeconds(1_800)) };

        TestAirports.RunFor(unedited, NineOClockFrames);
        TestAirports.RunFor(edited, NineOClockFrames);
        edited.Submit(new ReplaceTimetable(edited.Timetable.WithSlot(later).Value));
        TestAirports.RunFor(unedited, 5 * 60);
        TestAirports.RunFor(edited, 5 * 60);

        Assert.Equal(
            OfFlight(unedited, 12).Where(milestone => milestone.Kind is MilestoneKind.Landed or MilestoneKind.InBlock).ToList(),
            OfFlight(edited, 12).Where(milestone => milestone.Kind is MilestoneKind.Landed or MilestoneKind.InBlock).ToList());
    }

    [Fact]
    public void The_same_commands_at_the_same_frames_give_the_same_world()
    {
        var first = TestAirports.Rush(calm: false);
        var second = TestAirports.Rush(calm: false);

        foreach (var airport in new[] { first, second })
        {
            TestAirports.RunFor(airport, NineOClockFrames);
            airport.Submit(Without(airport, 12));
            TestAirports.RunFor(airport, 3 * 60);
        }

        Assert.Equal(first.Milestones, second.Milestones);
        Assert.Equal(first.CommandLog.Select(applied => (applied.Receipt, applied.Tick)), second.CommandLog.Select(applied => (applied.Receipt, applied.Tick)));
    }

    [Fact]
    public void Every_command_is_a_sealed_record_that_holds_no_delegates()
    {
        var commandTypes = typeof(AirportCommand).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false } && type.IsAssignableTo(typeof(AirportCommand)))
            .ToList();

        Assert.NotEmpty(commandTypes);
        Assert.All(commandTypes, type => Assert.True(type.IsSealed));
        Assert.All(commandTypes, type => Assert.NotNull(type.GetMethod("<Clone>$")));
        Assert.All(
            commandTypes,
            type => Assert.DoesNotContain(type.GetProperties(), property => property.PropertyType.IsAssignableTo(typeof(Delegate))));
    }
}
