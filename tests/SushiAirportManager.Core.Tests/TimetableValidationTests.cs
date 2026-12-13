using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TimetableValidationTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static SimulationTime At(int hour, int minute = 0) => SimulationTime.FromSeconds((hour * 3_600) + (minute * 60));

    private static TimetableSlot Slot(
        int id,
        int gate,
        SimulationTime arrival,
        SimulationTime departure,
        AircraftSizeClass size = AircraftSizeClass.Medium) =>
        new(new SlotId(id), new AirlineId(1), size, new GateId(gate), arrival, departure);

    private static IReadOnlyList<TimetableIssue> IssuesOf(params TimetableSlot[] slots)
    {
        var result = Timetable.Create(slots, _airfield);

        Assert.False(result.IsSuccess);

        return result.Error;
    }

    private static IReadOnlyList<SlotId> SlotsOf(TimetableIssue issue) => TimetableIssueText.SlotsOf(issue);

    [Fact]
    public void A_well_formed_timetable_passes() =>
        Assert.True(Timetable.Create([Slot(1, 1, At(6), At(7)), Slot(2, 1, At(8), At(9)), Slot(3, 2, At(6), At(7))], _airfield).IsSuccess);

    [Theory]
    [InlineData(0)]
    [InlineData(1_000)]
    [InlineData(-4)]
    public void A_slot_number_outside_one_to_nine_hundred_ninety_nine_is_rejected(int number)
    {
        var issue = Assert.Single(IssuesOf(Slot(number, 1, At(6), At(7))));

        Assert.Equal(new SlotNumberOutOfRange(new SlotId(number)), issue);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(999)]
    public void The_lowest_and_highest_slot_numbers_are_allowed(int number) =>
        Assert.True(Timetable.Create([Slot(number, 1, At(6), At(7))], _airfield).IsSuccess);

    [Fact]
    public void An_arrival_at_twenty_four_hours_or_later_is_rejected()
    {
        var issue = Assert.Single(IssuesOf(Slot(1, 1, At(24), At(25))));

        Assert.Equal(new SlotArrivalOutsideDay(new SlotId(1)), issue);
    }

    [Fact]
    public void A_negative_arrival_is_rejected()
    {
        var issue = Assert.Single(IssuesOf(Slot(1, 1, SimulationTime.Zero.Minus(At(1)), At(1))));

        Assert.Equal(new SlotArrivalOutsideDay(new SlotId(1)), issue);
    }

    [Fact]
    public void Structural_problems_are_reported_without_looking_for_conflicts()
    {
        var issues = IssuesOf(Slot(0, 1, At(6), At(7)), Slot(1, 1, At(6), At(7)), Slot(2, 1, At(6, 30), At(7, 30)));

        Assert.Equal([new SlotNumberOutOfRange(new SlotId(0))], issues);
    }

    [Fact]
    public void A_duplicate_slot_number_is_reported_once()
    {
        var issues = IssuesOf(Slot(5, 1, At(6), At(7)), Slot(5, 2, At(8), At(9)));

        var issue = Assert.Single(issues);
        Assert.Equal(new SlotConflict(new DuplicateFlight(new FlightId(5))), issue);
    }

    [Fact]
    public void An_aircraft_too_big_for_its_gate_is_reported_once_against_the_slot()
    {
        var issue = Assert.Single(IssuesOf(Slot(4, 1, At(6), At(8), AircraftSizeClass.Heavy)));

        Assert.IsType<SlotConflict>(issue);
        Assert.IsType<SizeExceedsGate>(((SlotConflict)issue).Cause);
        Assert.Equal([new SlotId(4)], SlotsOf(issue));
    }

    [Fact]
    public void An_unknown_gate_is_reported_once_against_the_slot()
    {
        var issue = Assert.Single(IssuesOf(Slot(4, 99, At(6), At(7))));

        Assert.IsType<UnknownGate>(((SlotConflict)issue).Cause);
        Assert.Equal([new SlotId(4)], SlotsOf(issue));
    }

    [Fact]
    public void A_turnaround_that_is_too_short_is_reported_once_against_the_slot()
    {
        var issue = Assert.Single(IssuesOf(Slot(4, 1, At(6), At(6, 10))));

        Assert.IsType<DepartureTooSoon>(((SlotConflict)issue).Cause);
        Assert.Equal([new SlotId(4)], SlotsOf(issue));
    }

    [Fact]
    public void Two_slots_on_one_gate_at_the_same_time_overlap_once()
    {
        var issue = Assert.Single(IssuesOf(Slot(1, 1, At(6), At(8)), Slot(2, 1, At(7), At(9))));

        Assert.IsType<GateOverlap>(((SlotConflict)issue).Cause);
        Assert.Equal([new SlotId(1), new SlotId(2)], SlotsOf(issue));
    }

    [Fact]
    public void An_overnight_stay_that_runs_into_the_next_days_first_arrival_overlaps_once()
    {
        var late = Slot(1, 1, At(20), At(25, 30));
        var early = Slot(2, 1, At(1), At(2, 30));

        var issue = Assert.Single(IssuesOf(late, early));

        Assert.IsType<GateOverlap>(((SlotConflict)issue).Cause);
        Assert.Equal([new SlotId(1), new SlotId(2)], SlotsOf(issue));
    }

    [Fact]
    public void An_overnight_stay_that_clears_the_gate_before_the_next_arrival_is_fine() =>
        Assert.True(Timetable.Create([Slot(1, 1, At(20), At(24, 30)), Slot(2, 1, At(1), At(2, 30))], _airfield).IsSuccess);

    [Fact]
    public void An_overnight_stay_is_held_to_the_gate_release_buffer()
    {
        var late = Slot(1, 1, At(20), At(25));
        var early = Slot(2, 1, At(1, 3), At(2, 30));

        var issue = Assert.Single(IssuesOf(late, early));

        Assert.Equal([new SlotId(1), new SlotId(2)], SlotsOf(issue));
    }

    [Fact]
    public void A_stay_of_a_whole_day_or_more_overlaps_its_own_next_visit()
    {
        var issue = Assert.Single(IssuesOf(Slot(7, 1, At(6), At(30, 10))));

        Assert.IsType<GateOverlap>(((SlotConflict)issue).Cause);
        Assert.Equal([new SlotId(7)], SlotsOf(issue));
    }

    [Fact]
    public void Every_problem_is_reported_not_just_the_first()
    {
        var issues = IssuesOf(
            Slot(1, 99, At(6), At(7)),
            Slot(2, 1, At(6), At(6, 5)),
            Slot(3, 1, At(10), At(12)),
            Slot(4, 1, At(11), At(13)));

        Assert.Equal(3, issues.Count);
    }

    [Fact]
    public void Adding_a_slot_that_conflicts_is_rejected_with_the_same_issue()
    {
        var timetable = Timetable.Create([Slot(1, 1, At(6), At(8))], _airfield).Value;

        var issue = Assert.Single(timetable.WithSlot(Slot(2, 1, At(7), At(9))).Error);

        Assert.Equal([new SlotId(1), new SlotId(2)], SlotsOf(issue));
    }

    [Fact]
    public void The_slots_of_a_structural_issue_are_the_slot_itself()
    {
        Assert.Equal([new SlotId(9)], SlotsOf(new SlotNumberOutOfRange(new SlotId(9))));
        Assert.Equal([new SlotId(9)], SlotsOf(new SlotArrivalOutsideDay(new SlotId(9))));
    }
}
