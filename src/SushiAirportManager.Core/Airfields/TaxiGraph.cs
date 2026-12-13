using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

internal sealed class TaxiGraph
{
    private readonly Dictionary<TaxiNodeId, List<(TaxiNodeId To, SimulationTime TravelTime)>> _adjacency = [];

    public static TaxiGraph From(IEnumerable<TaxiEdge> edges)
    {
        var graph = new TaxiGraph();

        foreach (var edge in edges)
        {
            graph.Connect(edge.From, edge.To, edge.TravelTime);
            graph.Connect(edge.To, edge.From, edge.TravelTime);
        }

        return graph;
    }

    public IReadOnlySet<TaxiNodeId> ReachableFrom(TaxiNodeId start)
    {
        var visited = new HashSet<TaxiNodeId> { start };
        var pending = new Stack<TaxiNodeId>([start]);

        while (pending.TryPop(out var node))
        {
            foreach (var (next, _) in NeighboursOf(node))
            {
                if (visited.Add(next))
                {
                    pending.Push(next);
                }
            }
        }

        return visited;
    }

    public TaxiRoute? ShortestRoute(TaxiNodeId from, TaxiNodeId to)
    {
        var bestKnown = new Dictionary<TaxiNodeId, SimulationTime> { [from] = SimulationTime.Zero };
        var arrivedBy = new Dictionary<TaxiNodeId, (TaxiNodeId Previous, SimulationTime LegTime)>();
        var pending = new PriorityQueue<TaxiNodeId, SimulationTime>();
        pending.Enqueue(from, SimulationTime.Zero);

        while (pending.TryDequeue(out var node, out var elapsed))
        {
            if (node == to)
            {
                return RouteTo(to, arrivedBy);
            }

            if (elapsed > bestKnown[node])
            {
                continue;
            }

            foreach (var (next, travelTime) in NeighboursOf(node))
            {
                var candidate = elapsed.Plus(travelTime);

                if (!bestKnown.TryGetValue(next, out var known) || candidate < known)
                {
                    bestKnown[next] = candidate;
                    arrivedBy[next] = (node, travelTime);
                    pending.Enqueue(next, candidate);
                }
            }
        }

        return null;
    }

    private static TaxiRoute RouteTo(
        TaxiNodeId destination,
        Dictionary<TaxiNodeId, (TaxiNodeId Previous, SimulationTime LegTime)> arrivedBy)
    {
        var nodes = new List<TaxiNodeId> { destination };
        var legTimes = new List<SimulationTime>();
        var current = destination;

        while (arrivedBy.TryGetValue(current, out var step))
        {
            nodes.Add(step.Previous);
            legTimes.Add(step.LegTime);
            current = step.Previous;
        }

        nodes.Reverse();
        legTimes.Reverse();

        return new TaxiRoute(nodes, legTimes);
    }

    private void Connect(TaxiNodeId from, TaxiNodeId to, SimulationTime travelTime)
    {
        if (!_adjacency.TryGetValue(from, out var neighbours))
        {
            neighbours = [];
            _adjacency[from] = neighbours;
        }

        neighbours.Add((to, travelTime));
    }

    private List<(TaxiNodeId To, SimulationTime TravelTime)> NeighboursOf(TaxiNodeId node) =>
        _adjacency.TryGetValue(node, out var neighbours) ? neighbours : [];
}
