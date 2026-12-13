using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Simulation;

public sealed class EventScheduler
{
    private readonly Action<SimulationEvent, SimulationTime> _dispatch;
    private readonly PriorityQueue<ScheduledEvent, (SimulationTime At, int Priority, long Sequence)> _queue = new();
    private readonly HashSet<long> _pending = [];
    private readonly HashSet<long> _cancelled = [];
    private long _nextSequence = 1;

    public EventScheduler(Action<SimulationEvent, SimulationTime> dispatch)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        _dispatch = dispatch;
    }

    public int PendingCount => _pending.Count;

    public int TombstoneCount => _cancelled.Count;

    public EventId Schedule(SimulationTime at, SimulationEvent simulationEvent, int priority = 0)
    {
        var sequence = _nextSequence++;

        _pending.Add(sequence);
        _queue.Enqueue(new ScheduledEvent(sequence, simulationEvent), (at, priority, sequence));

        return new EventId(sequence);
    }

    public bool Cancel(EventId id)
    {
        if (!_pending.Remove(id.Value))
        {
            return false;
        }

        _cancelled.Add(id.Value);
        CompactWhenTombstonesOutnumberLiveEvents();

        return true;
    }

    public int RunDueEvents(SimulationTime now)
    {
        var executed = 0;

        while (_queue.TryPeek(out var next, out var key) && key.At <= now)
        {
            _queue.Dequeue();

            if (_cancelled.Remove(next.Sequence))
            {
                continue;
            }

            _pending.Remove(next.Sequence);
            _dispatch(next.Event, key.At);
            executed++;
        }

        return executed;
    }

    private void CompactWhenTombstonesOutnumberLiveEvents()
    {
        if (_cancelled.Count <= _pending.Count)
        {
            return;
        }

        var survivors = _queue.UnorderedItems.Where(item => !_cancelled.Contains(item.Element.Sequence)).ToList();

        _queue.Clear();
        _cancelled.Clear();

        foreach (var (element, key) in survivors)
        {
            _queue.Enqueue(element, key);
        }
    }

    private readonly record struct ScheduledEvent(long Sequence, SimulationEvent Event);
}
