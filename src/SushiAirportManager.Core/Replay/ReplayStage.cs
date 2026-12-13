using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

internal sealed record ReplayStage(
    Placement Placement,
    SimulationTime From,
    SimulationTime Until,
    TaxiNodeId Node,
    TaxiRoute? Route = null,
    RunwayId? Runway = null)
{
    public bool Contains(SimulationTime time) => time >= From && time < Until;
}
