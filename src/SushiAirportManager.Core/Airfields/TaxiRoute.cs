using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

public sealed class TaxiRoute
{
    public TaxiRoute(IReadOnlyList<TaxiNodeId> nodes, IReadOnlyList<SimulationTime> legTimes)
    {
        Nodes = nodes;
        LegTimes = legTimes;
        Duration = TotalOf(legTimes);
    }

    public IReadOnlyList<TaxiNodeId> Nodes { get; }

    public IReadOnlyList<SimulationTime> LegTimes { get; }

    public SimulationTime Duration { get; }

    public RoutePoint PointAt(SimulationTime elapsed)
    {
        var remaining = Math.Clamp(elapsed.TotalSeconds, 0, Duration.TotalSeconds);

        for (var leg = 0; leg < LegTimes.Count; leg++)
        {
            var legSeconds = LegTimes[leg].TotalSeconds;

            if (remaining < legSeconds)
            {
                return new RoutePoint(Nodes[leg], Nodes[leg + 1], remaining / legSeconds);
            }

            remaining -= legSeconds;
        }

        return new RoutePoint(Nodes[^Math.Min(2, Nodes.Count)], Nodes[^1], Nodes.Count == 1 ? 0 : 1);
    }

    private static SimulationTime TotalOf(IReadOnlyList<SimulationTime> legTimes)
    {
        var total = SimulationTime.Zero;

        for (var leg = 0; leg < legTimes.Count; leg++)
        {
            total = total.Plus(legTimes[leg]);
        }

        return total;
    }
}
