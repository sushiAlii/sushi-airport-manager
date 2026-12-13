using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed record DayRules(
    RunwayTimings Runway,
    double LateInboundChance,
    TriangularRange LatenessMinutes,
    TriangularRange TurnaroundFactor,
    SimulationTime MaxHolding)
{
    public static DayRules Default { get; } = new(
        Runway: RunwayTimings.Default,
        LateInboundChance: 0.4,
        LatenessMinutes: new TriangularRange(Min: 0, Mode: 5, Max: 60),
        TurnaroundFactor: new TriangularRange(Min: 0.9, Mode: 1.0, Max: 1.6),
        MaxHolding: SimulationTime.FromSeconds(30 * 60));

    public static DayRules Calm { get; } = Default with
    {
        LateInboundChance = 0,
        LatenessMinutes = TriangularRange.Fixed(0),
        TurnaroundFactor = TriangularRange.Fixed(1),
    };
}
