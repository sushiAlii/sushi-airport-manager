using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal static class RandomLayouts
{
    public static AirfieldDraft Draft(ulong seed)
    {
        var random = new SeededRandom(seed);
        var nodes = Enumerable.Range(1, 3 + random.NextInt(6)).Select(number => new TaxiNodeId(number)).ToList();
        var runwayCount = 1 + random.NextInt(2);
        var gateCount = 1 + random.NextInt(3);

        var edges = new List<TaxiEdge>();

        foreach (var first in nodes)
        {
            foreach (var second in nodes.Where(other => other.Value > first.Value))
            {
                if (random.NextDouble() < 0.35)
                {
                    edges.Add(new TaxiEdge(first, second, SimulationTime.FromSeconds(10 + random.NextInt(50))));
                }
            }
        }

        var runwayNodes = Shuffled(nodes, random).Take(runwayCount).ToList();
        var standNodes = Shuffled(nodes, random).Take(gateCount).ToList();

        return new AirfieldDraft(
            Nodes: nodes,
            Runways: [.. runwayNodes.Select((node, index) => new Runway(new RunwayId(index + 1), $"R{index + 1}", node))],
            Gates:
            [
                .. standNodes.Select((node, index) =>
                    new Gate(new GateId(index + 1), $"G{index + 1}", node, AircraftSizeClass.Super)),
            ],
            Edges: edges);
    }

    private static List<TaxiNodeId> Shuffled(IEnumerable<TaxiNodeId> nodes, SeededRandom random) =>
        [.. nodes.OrderBy(_ => random.NextUInt32())];
}
