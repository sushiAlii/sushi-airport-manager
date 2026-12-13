using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Live;

internal static class LedgerWriter
{
    public static LedgerEntry? EntryFor(FlightMilestone milestone, FlightOutcome outcome, ScoringRules rules) =>
        milestone.Kind switch
        {
            MilestoneKind.Landed => new FlightLanded(milestone.Flight, milestone.At),
            MilestoneKind.InBlock => LateArrival(milestone, outcome, rules),
            MilestoneKind.OffBlock => LateDeparture(milestone, outcome, rules),
            MilestoneKind.TookOff => new FlightDeparted(milestone.Flight, milestone.At),
            MilestoneKind.Diverted => new FlightDiverted(milestone.Flight, milestone.At, outcome.Delays),
            _ => throw new ArgumentOutOfRangeException(nameof(milestone), milestone, "Unknown milestone."),
        };

    private static ArrivedLate? LateArrival(FlightMilestone milestone, FlightOutcome outcome, ScoringRules rules) =>
        outcome.ArrivalDelay is { } delay && !rules.IsOnTime(delay)
            ? new ArrivedLate(milestone.Flight, milestone.At, delay, DelayCauses.OfArrival(outcome))
            : null;

    private static DepartedLate? LateDeparture(FlightMilestone milestone, FlightOutcome outcome, ScoringRules rules) =>
        outcome.DepartureDelay is { } delay && !rules.IsOnTime(delay)
            ? new DepartedLate(milestone.Flight, milestone.At, delay, DelayCauses.OfDeparture(outcome))
            : null;
}
