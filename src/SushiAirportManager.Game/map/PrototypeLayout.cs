using Godot;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Game.Map;

public static class PrototypeLayout
{
    private const int AirborneStackSize = 5;
    private const int StandStackSize = 4;
    private const int TakeoffStackSize = 8;

    private static readonly Vector2 _airborneStep = new(0, -34);
    private static readonly Vector2 _airborneOverflow = new(40, 0);
    private static readonly Vector2 _standStep = new(0, -32);
    private static readonly Vector2 _standOverflow = new(-34, 0);
    private static readonly Vector2 _takeoffStep = new(36, 0);
    private static readonly Vector2 _takeoffOverflow = new(0, -30);

    private static readonly Dictionary<TaxiNodeId, Vector2> _nodes = new()
    {
        [new TaxiNodeId(1)] = new Vector2(160, 560),
        [new TaxiNodeId(2)] = new Vector2(480, 560),
        [new TaxiNodeId(3)] = new Vector2(480, 820),
        [new TaxiNodeId(4)] = new Vector2(820, 420),
        [new TaxiNodeId(5)] = new Vector2(820, 620),
        [new TaxiNodeId(6)] = new Vector2(820, 760),
        [new TaxiNodeId(7)] = new Vector2(820, 920),
        [new TaxiNodeId(8)] = new Vector2(320, 720),
        [new TaxiNodeId(9)] = new Vector2(320, 920),
        [new TaxiNodeId(10)] = new Vector2(480, 420),
        [new TaxiNodeId(11)] = new Vector2(620, 380),
        [new TaxiNodeId(12)] = new Vector2(340, 400),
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
        var place = marker.QueuePosition;

        return marker.Placement switch
        {
            Placement.Airborne => Stacked(RunwayTop, place, AirborneStackSize, _airborneStep, _airborneOverflow),
            Placement.Landing => RunwayTop.Lerp(from, fraction),
            Placement.TakingOff => from.Lerp(RunwayBottom, fraction),
            Placement.WaitingAtStand => Stacked(from, place, StandStackSize, _standStep, _standOverflow),
            Placement.QueuedForTakeoff => Stacked(from, place, TakeoffStackSize, _takeoffStep, _takeoffOverflow),
            Placement.Taxiing => from.Lerp(to, fraction),
            Placement.AtGate => from,
            _ => throw new ArgumentOutOfRangeException(nameof(marker), marker.Placement, "Unknown placement."),
        };
    }

    private static Vector2 Stacked(Vector2 origin, int place, int stackSize, Vector2 step, Vector2 overflow) =>
        origin + (step * ((place % stackSize) + 1)) + (overflow * (place / stackSize));
}
