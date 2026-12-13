using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

public sealed record ReplaySnapshot(SimulationTime Time, IReadOnlyList<FlightMarker> Markers, QueueCounts Queues);
