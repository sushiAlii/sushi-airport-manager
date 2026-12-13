namespace SushiAirportManager.Core.Flights;

public sealed class DraftReport(Schedule? schedule, IReadOnlyDictionary<FlightId, IReadOnlyList<string>> messages)
{
    public Schedule? Schedule { get; } = schedule;

    public bool CanRun => Schedule is { Flights.Count: > 0 };

    public bool HasMessages => messages.Count > 0;

    public IReadOnlyList<string> MessagesFor(FlightId flight) =>
        messages.TryGetValue(flight, out var found) ? found : [];
}
