using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Airlines;

public sealed record CampaignDay(
    DayResult Result,
    Schedule Flown,
    AirlineRelations Relations,
    IReadOnlyList<StandingChange> Changes);
