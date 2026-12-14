using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Reputation;

internal static class ReputationEvents
{
    public static ReputationReason? For(FlightMilestone milestone, FlightOutcome outcome, ScoringRules rules) =>
        milestone.Kind switch
        {
            MilestoneKind.InBlock => Punctuality(outcome.ArrivalDelay, ReputationReason.ArrivedOnTime, ReputationReason.ArrivedLate, rules),
            MilestoneKind.OffBlock => Punctuality(outcome.DepartureDelay, ReputationReason.DepartedOnTime, ReputationReason.DepartedLate, rules),
            MilestoneKind.Diverted => ReputationReason.Diverted,
            MilestoneKind.Landed or MilestoneKind.TookOff => null,
            _ => throw new ArgumentOutOfRangeException(nameof(milestone), milestone, "Unknown milestone."),
        };

    private static ReputationReason? Punctuality(SimulationTime? delay, ReputationReason onTime, ReputationReason late, ScoringRules rules)
    {
        if (delay is not { } measured)
        {
            return null;
        }

        return rules.IsOnTime(measured) ? onTime : late;
    }
}
