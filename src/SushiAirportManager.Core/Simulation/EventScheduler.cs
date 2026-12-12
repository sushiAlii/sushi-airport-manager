using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Simulation;

public sealed class EventScheduler
{
    private readonly PriorityQueue<Action, (SimulationTime At, long Sequence)> _queue = new();
    private long _nextSequence;

    public int PendingCount => _queue.Count;

    public void Schedule(SimulationTime at, Action action) =>
        _queue.Enqueue(action, (at, _nextSequence++));

    public int RunDueEvents(SimulationTime now)
    {
        var executed = 0;

        while (_queue.TryPeek(out _, out var priority) && priority.At <= now)
        {
            _queue.Dequeue().Invoke();
            executed++;
        }

        return executed;
    }
}
