using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Scoring;

public sealed record ScoringRules(FeeTable Fees, SimulationTime OnTimeThreshold)
{
    public static ScoringRules Default { get; } = new(
        Fees: FeeTable.Default,
        OnTimeThreshold: SimulationTime.FromSeconds(15 * 60));
}
