using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public sealed class Schedule
{
    private Schedule(IEnumerable<Flight> flights, Airfield airfield)
    {
        Flights = [.. flights.OrderBy(flight => flight.Arrival).ThenBy(flight => flight.Id.Value)];
        Airfield = airfield;
    }

    public static SimulationTime GateReleaseBuffer => SimulationTime.FromSeconds(300);

    public Airfield Airfield { get; }

    public IReadOnlyList<Flight> Flights { get; }

    public static Result<Schedule, IReadOnlyList<ScheduleIssue>> Create(IEnumerable<Flight> flights, Airfield airfield)
    {
        var all = flights.ToList();
        var issues = ScheduleValidator.Validate(all, airfield);

        return issues.Count == 0
            ? Result<Schedule, IReadOnlyList<ScheduleIssue>>.Success(new Schedule(all, airfield))
            : Result<Schedule, IReadOnlyList<ScheduleIssue>>.Failure(issues);
    }

    public Result<Schedule, IReadOnlyList<ScheduleIssue>> WithFlight(Flight flight) =>
        Create([.. Flights.Where(existing => existing.Id != flight.Id), flight], Airfield);

    public Schedule WithoutFlight(FlightId id) =>
        new(Flights.Where(existing => existing.Id != id), Airfield);
}
