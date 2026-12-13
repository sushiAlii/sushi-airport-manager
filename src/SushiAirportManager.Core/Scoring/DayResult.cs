using SushiAirportManager.Core.Operations;

namespace SushiAirportManager.Core.Scoring;

public sealed record DayResult(DayScore Score, IReadOnlyList<FlightOutcome> Outcomes);
