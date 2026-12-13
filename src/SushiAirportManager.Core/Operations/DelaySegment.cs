using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed record DelaySegment(DelayCause Cause, SimulationTime Duration);
