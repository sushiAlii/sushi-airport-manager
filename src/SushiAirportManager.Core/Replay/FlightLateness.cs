using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

internal static class FlightLateness
{
    public static SimulationTime At(FlightOutcome outcome, SimulationTime time)
    {
        var lateness = outcome switch
        {
            { OffBlock: { } offBlock } when time >= offBlock => offBlock.Minus(outcome.ScheduledDeparture),
            { InBlock: { } inBlock } when time >= inBlock => time.Minus(outcome.ScheduledDeparture),
            _ => time.Minus(outcome.ScheduledArrival),
        };

        return SimulationTime.Max(SimulationTime.Zero, lateness);
    }
}
