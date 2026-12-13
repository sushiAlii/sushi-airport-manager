namespace SushiAirportManager.Core.Flights;

public sealed class TimetableDraftReport(Timetable? timetable, IReadOnlyDictionary<SlotId, IReadOnlyList<string>> messages)
{
    public Timetable? Timetable { get; } = timetable;

    public bool CanApply => Timetable is not null;

    public bool HasMessages => messages.Count > 0;

    public IReadOnlyList<string> MessagesFor(SlotId slot) =>
        messages.TryGetValue(slot, out var found) ? found : [];
}
