namespace SushiAirportManager.Core.Flights;

public static class TimetableIssueText
{
    public static IReadOnlyList<SlotId> SlotsOf(TimetableIssue issue) => issue switch
    {
        SlotNumberOutOfRange outOfRange => [outOfRange.Slot],
        SlotArrivalOutsideDay outsideDay => [outsideDay.Slot],
        SlotConflict conflict => [.. ScheduleIssueText.FlightsOf(conflict.Cause).Select(FlightNumbering.SlotOf).Distinct()],
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown timetable issue."),
    };
}
