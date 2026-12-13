using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Runways;

public sealed record RunwayMovement(
    MovementRequest Request,
    RunwayId Runway,
    SimulationTime Start,
    SimulationTime Vacated)
{
    public SimulationTime Delay => new(Start.Milliseconds - Request.RequestedAt.Milliseconds);
}
