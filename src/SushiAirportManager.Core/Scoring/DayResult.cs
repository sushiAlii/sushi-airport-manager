using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;

namespace SushiAirportManager.Core.Scoring;

public sealed record DayResult(DayScore Score, IReadOnlyList<FlightOutcome> Outcomes, DayReplay Replay);
