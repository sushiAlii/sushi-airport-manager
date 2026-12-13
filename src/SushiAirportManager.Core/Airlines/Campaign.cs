using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Airlines;

public static class Campaign
{
    public static CampaignDay PlayDay(
        Schedule schedule,
        DayRules rules,
        ScoringRules scoring,
        AirlineRelations relations,
        ulong seed)
    {
        var flown = relations.Operating(schedule);
        var result = Day.Play(flown, rules, scoring, seed);
        var aftermath = relations.AfterDay(flown, result.Score);

        return new CampaignDay(result, flown, aftermath.Relations, aftermath.Changes);
    }
}
