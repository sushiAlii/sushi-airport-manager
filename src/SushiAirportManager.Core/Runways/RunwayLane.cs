using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Runways;

internal sealed class RunwayLane(RunwayId id)
{
    public RunwayId Id { get; } = id;

    public RunwayMovement? Last { get; set; }
}
