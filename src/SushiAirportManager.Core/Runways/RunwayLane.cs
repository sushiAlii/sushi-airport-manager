using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Runways;

internal sealed class RunwayLane(RunwayId id)
{
    public RunwayId Id { get; } = id;

    public RunwayMovement? Last { get; set; }

    public SimulationTime FreeFrom => Last?.Vacated ?? SimulationTime.Zero;

    public bool IsFreeAt(SimulationTime time) => FreeFrom <= time;
}
