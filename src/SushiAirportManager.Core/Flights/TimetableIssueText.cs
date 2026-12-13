using System.Globalization;
using SushiAirportManager.Core.Airfields;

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

    public static string Describe(TimetableIssue issue, Airfield airfield) => issue switch
    {
        SlotNumberOutOfRange outOfRange => string.Create(
            CultureInfo.InvariantCulture,
            $"Slot {outOfRange.Slot.Value} must be numbered 1 to {FlightNumbering.LastSlot}."),
        SlotArrivalOutsideDay outsideDay => string.Create(
            CultureInfo.InvariantCulture,
            $"Slot {outsideDay.Slot.Value} must arrive between 00:00 and 23:59."),
        SlotConflict conflict => ScheduleIssueText.Describe(conflict.Cause, airfield),
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown timetable issue."),
    };
}
