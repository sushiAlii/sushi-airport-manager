namespace SushiAirportManager.Core.Flights;

public abstract record TimetableIssue;

public sealed record SlotNumberOutOfRange(SlotId Slot) : TimetableIssue;

public sealed record SlotArrivalOutsideDay(SlotId Slot) : TimetableIssue;

public sealed record SlotConflict(ScheduleIssue Cause) : TimetableIssue;
