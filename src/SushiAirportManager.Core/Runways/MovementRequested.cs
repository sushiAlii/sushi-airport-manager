using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Runways;

public sealed record MovementRequested(MovementRequest Request) : SimulationEvent;
