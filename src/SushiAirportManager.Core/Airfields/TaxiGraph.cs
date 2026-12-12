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
