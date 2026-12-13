using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Scoring;

public sealed record ScoringRules(FeeTable Fees, SimulationTime OnTimeThreshold, double GridlockShare)
{
    public static ScoringRules Default { get; } = new(
        Fees: FeeTable.Default,
        OnTimeThreshold: SimulationTime.FromSeconds(15 * 60),
        GridlockShare: 0.20);

    public bool IsOnTime(SimulationTime? delay) => delay is { } late && late < OnTimeThreshold;
}
