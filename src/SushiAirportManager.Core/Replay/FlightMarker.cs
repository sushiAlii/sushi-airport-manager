using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

public sealed record FlightMarker(
    FlightId Flight,
    AirlineId Airline,
    AircraftSizeClass Size,
    Placement Placement,
    RoutePoint Position,
    RunwayId? Runway,
    int QueuePosition,
    SimulationTime Behind);
