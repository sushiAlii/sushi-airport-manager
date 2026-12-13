using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;

namespace SushiAirportManager.Core.Operations;

public sealed record LiveFlight(Flight Flight, FlightOutcome Outcome, RunwayMovement? Arrival, RunwayMovement? Departure);
