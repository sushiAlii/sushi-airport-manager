using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public static class ScheduleDraftChecker
{
    public static DraftReport Check(IReadOnlyList<FlightDraft> drafts, Airfield airfield)
    {
        var parsed = drafts.Select(Parse).ToList();
        var timeMessages = parsed.SelectMany(TimeMessagesOf).ToList();

        return timeMessages.Count > 0
            ? new DraftReport(null, Grouped(timeMessages))
            : CheckSchedule(parsed, airfield);
    }

    private static DraftReport CheckSchedule(IReadOnlyList<ParsedDraft> parsed, Airfield airfield)
    {
        var flights = parsed.Select(draft => new Flight(
            draft.Draft.Id,
            draft.Draft.Airline,
            draft.Draft.Size,
            draft.Draft.Gate,
            draft.Arrival.Value,
            draft.Departure.Value));

        var result = Schedule.Create(flights, airfield);

        return result.IsSuccess
            ? new DraftReport(result.Value, Grouped([]))
            : new DraftReport(null, Grouped(result.Error.SelectMany(issue => MessagesOf(issue, airfield))));
    }

    private static IEnumerable<(FlightId Flight, string Message)> MessagesOf(ScheduleIssue issue, Airfield airfield)
    {
        var text = ScheduleIssueText.Describe(issue, airfield);

        return ScheduleIssueText.FlightsOf(issue).Select(flight => (flight, text));
    }

    private static IEnumerable<(FlightId Flight, string Message)> TimeMessagesOf(ParsedDraft parsed)
    {
        var flight = parsed.Draft.Id;

        if (!parsed.Arrival.IsSuccess)
        {
            yield return (flight, TimeMessage(flight, "arrival", parsed.Arrival.Error));
        }

        if (!parsed.Departure.IsSuccess)
        {
            yield return (flight, TimeMessage(flight, "departure", parsed.Departure.Error));
        }
    }

    private static string TimeMessage(FlightId flight, string field, ClockTimeIssue issue) => issue switch
    {
        ClockTimeIssue.NotHoursAndMinutes => $"Flight {flight.Value} {field} must be a time like 06:30.",
        ClockTimeIssue.MinutesOutOfRange => $"Flight {flight.Value} {field} minutes must be 00 to 59.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown clock time issue."),
    };

    private static ParsedDraft Parse(FlightDraft draft) =>
        new(draft, ClockTimes.Parse(draft.Arrival), ClockTimes.Parse(draft.Departure));

    private static Dictionary<FlightId, IReadOnlyList<string>> Grouped(IEnumerable<(FlightId Flight, string Message)> messages) =>
        messages
            .GroupBy(entry => entry.Flight)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)[.. group.Select(entry => entry.Message)]);

    private sealed record ParsedDraft(
        FlightDraft Draft,
        Result<SimulationTime, ClockTimeIssue> Arrival,
        Result<SimulationTime, ClockTimeIssue> Departure);
}
