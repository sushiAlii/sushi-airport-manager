using Godot;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Replay;

namespace SushiAirportManager.Game.Map;

public static class PrototypeLayout
{
    private const float AirborneSpacing = 34;
    private const float AirborneTopLimit = 24;
    private const float StandQueueSpacing = 32;
    private const float TakeoffQueueSpacing = 36;

    private static readonly Dictionary<TaxiNodeId, Vector2> _nodes = new()
    {
        [new TaxiNodeId(1)] = new Vector2(160, 560),
        [new TaxiNodeId(2)] = new Vector2(480, 560),
        [new TaxiNodeId(3)] = new Vector2(480, 820),
        [new TaxiNodeId(4)] = new Vector2(820, 420),
        [new TaxiNodeId(5)] = new Vector2(820, 620),
        [new TaxiNodeId(6)] = new Vector2(820, 760),
        [new TaxiNodeId(7)] = new Vector2(820, 920),
    };

    public static Vector2 RunwayTop { get; } = new(160, 200);

    public static Vector2 RunwayBottom { get; } = new(160, 980);

    public static Rect2 Terminal { get; } = new(900, 360, 100, 620);

    public static Vector2 PositionOf(TaxiNodeId node) => _nodes[node];

    public static Vector2 PositionOf(FlightMarker marker)
    {
        var from = PositionOf(marker.Position.From);
        var to = PositionOf(marker.Position.To);
        var fraction = (float)marker.Position.Fraction;
        var queued = marker.QueuePosition + 1;

        return marker.Placement switch
        {
            Placement.Airborne => new Vector2(RunwayTop.X, Math.Max(AirborneTopLimit, RunwayTop.Y - (AirborneSpacing * queued))),
            Placement.Landing => RunwayTop.Lerp(from, fraction),
            Placement.TakingOff => from.Lerp(RunwayBottom, fraction),
            Placement.WaitingAtStand => from + new Vector2(0, -StandQueueSpacing * queued),
            Placement.QueuedForTakeoff => from + new Vector2(TakeoffQueueSpacing * queued, 0),
            Placement.Taxiing => from.Lerp(to, fraction),
            Placement.AtGate => from,
            _ => throw new ArgumentOutOfRangeException(nameof(marker), marker.Placement, "Unknown placement."),
        };
    }
}
