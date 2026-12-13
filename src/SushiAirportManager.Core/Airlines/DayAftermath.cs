namespace SushiAirportManager.Core.Airlines;

public sealed record DayAftermath(AirlineRelations Relations, IReadOnlyList<StandingChange> Changes);
