namespace SushiAirportManager.Core.Replay;

public sealed record QueueCounts(int Airborne, int WaitingForGate, int QueuedForTakeoff, int AtGates)
{
    internal static QueueCounts Of(IReadOnlyList<FlightMarker> markers)
    {
        var airborne = 0;
        var waitingForGate = 0;
        var queuedForTakeoff = 0;
        var atGates = 0;

        foreach (var marker in markers)
        {
            switch (marker.Placement)
            {
                case Placement.Airborne:
                    airborne++;
                    break;
                case Placement.WaitingAtStand:
                    waitingForGate++;
                    break;
                case Placement.QueuedForTakeoff:
                    queuedForTakeoff++;
                    break;
                case Placement.AtGate:
                    atGates++;
                    break;
                case Placement.Landing:
                case Placement.TakingOff:
                case Placement.Taxiing:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(markers), marker.Placement, "Unknown placement.");
            }
        }

        return new QueueCounts(airborne, waitingForGate, queuedForTakeoff, atGates);
    }
}
