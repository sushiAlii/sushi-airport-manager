using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Flights;

internal static class ScheduleValidator
{
    public static IReadOnlyList<ScheduleIssue> Validate(IReadOnlyList<Flight> flights, Airfield airfield)
    {
        var gates = airfield.Gates.ToDictionary(gate => gate.Id);

        return
        [
            .. DuplicateFlights(flights),
            .. flights.Where(flight => !HasDefinedSize(flight)).Select(flight => new UndefinedSizeClass(flight.Id)),
            .. flights.SelectMany(flight => GateIssuesOf(flight, gates)),
            .. flights
                .Where(flight => HasDefinedSize(flight) && IsDepartingTooSoon(flight))
                .Select(flight => new DepartureTooSoon(flight.Id, Turnaround.MinimumFor(flight.Size))),
            .. GateOverlaps(flights),
        ];
    }

    private static IEnumerable<ScheduleIssue> DuplicateFlights(IEnumerable<Flight> flights) =>
        flights
            .GroupBy(flight => flight.Id)
            .Where(group => group.Count() > 1)
            .Select(group => new DuplicateFlight(group.Key));

    private static IEnumerable<ScheduleIssue> GateIssuesOf(Flight flight, Dictionary<GateId, Gate> gates)
    {
        if (!gates.TryGetValue(flight.Gate, out var gate))
        {
            yield return new UnknownGate(flight.Id, flight.Gate);
        }
        else if (HasDefinedSize(flight) && flight.Size > gate.MaxSize)
        {
            yield return new SizeExceedsGate(flight.Id, flight.Gate, flight.Size, gate.MaxSize);
        }
    }

    private static bool HasDefinedSize(Flight flight) => Enum.IsDefined(flight.Size);

    private static bool IsDepartingTooSoon(Flight flight) =>
        flight.Departure < flight.Arrival.Plus(Turnaround.MinimumFor(flight.Size));

    private static IEnumerable<ScheduleIssue> GateOverlaps(IEnumerable<Flight> flights) =>
        flights
            .GroupBy(flight => flight.Gate)
            .SelectMany(group => OverlappingPairs([.. group.OrderBy(flight => flight.Arrival).ThenBy(flight => flight.Id.Value)]));

    private static IEnumerable<ScheduleIssue> OverlappingPairs(IReadOnlyList<Flight> ordered) =>
        from earlier in Enumerable.Range(0, ordered.Count)
        from later in Enumerable.Range(earlier + 1, ordered.Count - earlier - 1)
        where ordered[later].Arrival < ordered[earlier].Departure.Plus(Schedule.GateReleaseBuffer)
        select new GateOverlap(ordered[earlier].Gate, ordered[earlier].Id, ordered[later].Id);
}
