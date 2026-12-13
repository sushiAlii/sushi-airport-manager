using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;

namespace SushiAirportManager.Core.Scoring;

public static class Day
{
    public static DayResult Play(Schedule schedule, DayRules rules, ScoringRules scoring, ulong seed)
    {
        var simulation = new DaySimulation(schedule, rules, seed);
        simulation.RunToEnd();

        return new DayResult(DayScoring.Score(schedule, simulation.Outcomes, scoring), simulation.Outcomes);
    }
}
