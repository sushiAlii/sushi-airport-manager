using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed record FlightLuck(SimulationTime InboundLateness, SimulationTime ActualTurnaround)
{
    private const ulong FlightSeedStride = 0x9E3779B97F4A7C15UL;

    public static FlightLuck Draw(DayRules rules, ulong daySeed, Flight flight)
    {
        var random = new SeededRandom(unchecked(daySeed + (ulong)flight.Id.Value * FlightSeedStride));
        var isLate = random.NextDouble() < rules.LateInboundChance;
        var latenessMinutes = rules.LatenessMinutes.DrawFrom(random);
        var turnaroundFactor = rules.TurnaroundFactor.DrawFrom(random);

        return new FlightLuck(
            isLate ? SimulationTime.FromSeconds(latenessMinutes * 60) : SimulationTime.Zero,
            SimulationTime.FromSeconds(Turnaround.MinimumFor(flight.Size).TotalSeconds * turnaroundFactor));
    }
}
