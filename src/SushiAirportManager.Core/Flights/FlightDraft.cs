using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Flights;

public sealed record FlightDraft(
    FlightId Id,
    AirlineId Airline,
    AircraftSizeClass Size,
    GateId Gate,
    string Arrival,
    string Departure);
