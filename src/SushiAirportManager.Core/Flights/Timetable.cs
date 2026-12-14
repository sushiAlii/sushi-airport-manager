using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public sealed class Timetable
{
    private Timetable(IEnumerable<TimetableSlot> slots, Airfield airfield)
    {
        Slots = [.. slots.OrderBy(slot => slot.Arrival).ThenBy(slot => slot.Id.Value)];
        Airfield = airfield;
    }

    public Airfield Airfield { get; }

    public IReadOnlyList<TimetableSlot> Slots { get; }

    public static Result<Timetable, IReadOnlyList<TimetableIssue>> Create(IEnumerable<TimetableSlot> slots, Airfield airfield)
    {
        var all = slots.ToList();
        var issues = TimetableValidator.Validate(all, airfield);

        return issues.Count == 0
            ? Result<Timetable, IReadOnlyList<TimetableIssue>>.Success(new Timetable(all, airfield))
            : Result<Timetable, IReadOnlyList<TimetableIssue>>.Failure(issues);
    }

    public Result<Timetable, IReadOnlyList<TimetableIssue>> WithSlot(TimetableSlot slot) =>
        Create([.. Slots.Where(existing => existing.Id != slot.Id), slot], Airfield);

    public Result<Timetable, IReadOnlyList<TimetableIssue>> WithAirfield(Airfield airfield)
    {
        ArgumentNullException.ThrowIfNull(airfield);

        return Create(Slots, airfield);
    }

    public Timetable WithoutSlot(SlotId id) =>
        new(Slots.Where(existing => existing.Id != id), Airfield);

    public IReadOnlyList<Flight> FlightsOnDay(SimulationDay day) =>
        [.. Slots.Select(slot => slot.FlightOn(day))];
}
