using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

internal static class TimetableValidator
{
    private static readonly SimulationDay[] _checkedDays = [new(0), new(1)];

    public static IReadOnlyList<TimetableIssue> Validate(IReadOnlyList<TimetableSlot> slots, Airfield airfield)
    {
        var structural = StructuralIssues(slots);

        return structural.Count > 0 ? structural : ConflictsOver(slots, airfield);
    }

    private static List<TimetableIssue> StructuralIssues(IReadOnlyList<TimetableSlot> slots) =>
    [
        .. slots.Where(slot => !FlightNumbering.IsValid(slot.Id)).Select(slot => new SlotNumberOutOfRange(slot.Id)),
        .. slots.Where(IsArrivingOutsideItsDay).Select(slot => new SlotArrivalOutsideDay(slot.Id)),
    ];

    private static bool IsArrivingOutsideItsDay(TimetableSlot slot) =>
        slot.Arrival < SimulationTime.Zero || slot.Arrival >= SimulationDay.Length;

    private static IReadOnlyList<TimetableIssue> ConflictsOver(IReadOnlyList<TimetableSlot> slots, Airfield airfield)
    {
        var flights = _checkedDays.SelectMany(day => slots.Select(slot => slot.FlightOn(day))).ToList();

        return
        [
            .. ScheduleValidator.Validate(flights, airfield)
                .Where(InvolvesTheFirstDay)
                .Select(issue => new SlotConflict(issue)),
        ];
    }

    private static bool InvolvesTheFirstDay(ScheduleIssue issue) =>
        ScheduleIssueText.FlightsOf(issue).Any(flight => FlightNumbering.DayOf(flight).Value == 0);
}
