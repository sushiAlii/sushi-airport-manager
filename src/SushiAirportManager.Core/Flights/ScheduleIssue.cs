using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public abstract record ScheduleIssue;

public sealed record DuplicateFlight(FlightId Flight) : ScheduleIssue;

public sealed record UndefinedSizeClass(FlightId Flight) : ScheduleIssue;

public sealed record UnknownGate(FlightId Flight, GateId Gate) : ScheduleIssue;

public sealed record SizeExceedsGate(
    FlightId Flight,
    GateId Gate,
    AircraftSizeClass Size,
    AircraftSizeClass GateMaximum) : ScheduleIssue;

public sealed record DepartureTooSoon(FlightId Flight, SimulationTime RequiredTurnaround) : ScheduleIssue;

public sealed record GateOverlap(GateId Gate, FlightId First, FlightId Second) : ScheduleIssue;
