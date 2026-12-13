using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Operations;

public sealed record FuelLimitReached(FlightId Flight) : SimulationEvent;
