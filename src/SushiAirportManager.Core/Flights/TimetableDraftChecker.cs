using System.Globalization;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public static class TimetableDraftChecker
{
    public static TimetableDraftReport Check(IReadOnlyList<SlotDraft> drafts, Airfield airfield)
    {
        var parsed = drafts.Select(Parse).ToList();
        var timeMessages = parsed.SelectMany(TimeMessagesOf).ToList();

        return timeMessages.Count > 0
            ? new TimetableDraftReport(null, Grouped(timeMessages))
            : CheckTimetable(parsed, airfield);
    }

    private static TimetableDraftReport CheckTimetable(IReadOnlyList<ParsedDraft> parsed, Airfield airfield)
    {
        var slots = parsed.Select(draft => new TimetableSlot(
            draft.Draft.Id,
            draft.Draft.Airline,
            draft.Draft.Size,
            draft.Draft.Gate,
            draft.Arrival.Value,
            draft.Departure.Value));

        var result = Timetable.Create(slots, airfield);

        return result.IsSuccess
            ? new TimetableDraftReport(result.Value, Grouped([]))
            : new TimetableDraftReport(null, Grouped(result.Error.SelectMany(issue => MessagesOf(issue, airfield))));
    }

    private static IEnumerable<(SlotId Slot, string Message)> MessagesOf(TimetableIssue issue, Airfield airfield)
    {
        var text = TimetableIssueText.Describe(issue, airfield);

        return TimetableIssueText.SlotsOf(issue).Select(slot => (slot, text));
    }

    private static IEnumerable<(SlotId Slot, string Message)> TimeMessagesOf(ParsedDraft parsed)
    {
        var slot = parsed.Draft.Id;

        if (!parsed.Arrival.IsSuccess)
        {
            yield return (slot, TimeMessage(slot, "arrival", parsed.Arrival.Error));
        }

        if (!parsed.Departure.IsSuccess)
        {
            yield return (slot, TimeMessage(slot, "departure", parsed.Departure.Error));
        }
    }

    private static string TimeMessage(SlotId slot, string field, ClockTimeIssue issue) => issue switch
    {
        ClockTimeIssue.NotHoursAndMinutes => string.Create(CultureInfo.InvariantCulture, $"Slot {slot.Value} {field} must be a time like 06:30."),
        ClockTimeIssue.MinutesOutOfRange => string.Create(CultureInfo.InvariantCulture, $"Slot {slot.Value} {field} minutes must be 00 to 59."),
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown clock time issue."),
    };

    private static ParsedDraft Parse(SlotDraft draft) =>
        new(draft, ClockTimes.Parse(draft.Arrival), ClockTimes.Parse(draft.Departure));

    private static Dictionary<SlotId, IReadOnlyList<string>> Grouped(IEnumerable<(SlotId Slot, string Message)> messages) =>
        messages
            .GroupBy(entry => entry.Slot)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)[.. group.Select(entry => entry.Message)]);

    private sealed record ParsedDraft(
        SlotDraft Draft,
        Result<SimulationTime, ClockTimeIssue> Arrival,
        Result<SimulationTime, ClockTimeIssue> Departure);
}
