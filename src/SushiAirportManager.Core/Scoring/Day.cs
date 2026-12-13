using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;

namespace SushiAirportManager.Core.Scoring;

public static class Day
{
    public static DayResult Play(Schedule schedule, DayRules rules, ScoringRules scoring, ulong seed)
    {
        var simulation = new DaySimulation(schedule, rules, seed);
        simulation.RunToEnd();

        return new DayResult(
            DayScoring.Score(schedule, simulation.Outcomes, scoring),
            simulation.Outcomes,
            DayReplay.From(schedule, simulation.Outcomes, simulation.RunwayMovements));
    }
}
