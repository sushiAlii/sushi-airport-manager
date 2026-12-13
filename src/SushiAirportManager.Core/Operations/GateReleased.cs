using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Operations;

public sealed record GateReleased(GateId Gate, FlightId Flight) : SimulationEvent;
