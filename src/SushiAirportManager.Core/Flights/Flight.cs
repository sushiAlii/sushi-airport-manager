using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public sealed record Flight(
    FlightId Id,
    AirlineId Airline,
    AircraftSizeClass Size,
    GateId Gate,
    SimulationTime Arrival,
    SimulationTime Departure);
