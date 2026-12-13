using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Scoring;

public abstract record FlightProblem(FlightId Flight, IReadOnlyList<DelaySegment> Causes)
{
    public DelayCause? MainCause => Causes.Count == 0 ? null : Causes.MaxBy(segment => segment.Duration)!.Cause;

    public abstract int LateEvents { get; }
}

public sealed record LateArrival(FlightId Flight, SimulationTime Delay, IReadOnlyList<DelaySegment> Causes)
    : FlightProblem(Flight, Causes)
{
    public override int LateEvents => 1;
}

public sealed record LateDeparture(FlightId Flight, SimulationTime Delay, IReadOnlyList<DelaySegment> Causes)
    : FlightProblem(Flight, Causes)
{
    public override int LateEvents => 1;
}

public sealed record Diverted(FlightId Flight, Money LostRevenue, IReadOnlyList<DelaySegment> Causes)
    : FlightProblem(Flight, Causes)
{
    public override int LateEvents => 2;
}
