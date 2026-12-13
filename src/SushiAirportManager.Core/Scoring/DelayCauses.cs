using SushiAirportManager.Core.Operations;

namespace SushiAirportManager.Core.Scoring;

public static class DelayCauses
{
    private static readonly DelayCause[] _arrival =
    [
        DelayCause.InboundLate,
        DelayCause.AirborneHolding,
        DelayCause.GateWait,
    ];

    private static readonly DelayCause[] _departure =
    [
        DelayCause.Reactionary,
        DelayCause.TurnaroundOverrun,
    ];

    public static IReadOnlyList<DelaySegment> OfArrival(FlightOutcome outcome) => CausesIn(outcome, _arrival);

    public static IReadOnlyList<DelaySegment> OfDeparture(FlightOutcome outcome) => CausesIn(outcome, _departure);

    private static IReadOnlyList<DelaySegment> CausesIn(FlightOutcome outcome, DelayCause[] causes) =>
        [.. outcome.Delays.Where(segment => causes.Contains(segment.Cause))];
}
