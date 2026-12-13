using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Runways;

public sealed record MovementRequest(
    FlightId Flight,
    MovementKind Kind,
    AircraftSizeClass Size,
    SimulationTime RequestedAt);
