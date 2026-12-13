using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

public sealed record LiveSnapshot(SimulationTime Time, IReadOnlyList<FlightMarker> Markers, QueueCounts Queues)
{
    public FlightMarker? MarkerOf(FlightId flight) => Markers.FirstOrDefault(marker => marker.Flight == flight);
}
