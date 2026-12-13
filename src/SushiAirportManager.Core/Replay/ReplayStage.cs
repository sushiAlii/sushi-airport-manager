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

    public RoutePoint PositionAt(SimulationTime time) =>
        this switch
        {
            { Route: { } route } => route.PointAt(time.Minus(From)),
            { Placement: Placement.Landing or Placement.TakingOff } => new RoutePoint(Node, Node, ProgressThrough(time)),
            _ => new RoutePoint(Node, Node, 0),
        };

    private double ProgressThrough(SimulationTime time) =>
        (double)(time.Milliseconds - From.Milliseconds) / (Until.Milliseconds - From.Milliseconds);
}
