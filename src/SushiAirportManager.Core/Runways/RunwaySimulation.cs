using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Runways;

public sealed class RunwaySimulation
{
    private readonly EventScheduler _scheduler = new();
    private readonly RunwayTimings _timings;
    private readonly Action<RunwayMovement> _onAssigned;
    private readonly List<RunwayLane> _lanes;
    private readonly List<MovementRequest> _waiting = [];
    private readonly HashSet<SimulationTime> _dispatchTimes = [];
    private readonly List<RunwayMovement> _movements = [];
    private SimulationTime _clock = SimulationTime.Zero;

    public RunwaySimulation(Airfield airfield, RunwayTimings timings, Action<RunwayMovement> onAssigned)
    {
        _timings = timings;
        _onAssigned = onAssigned;
        _lanes = [.. airfield.Runways.OrderBy(runway => runway.Id.Value).Select(runway => new RunwayLane(runway.Id))];
    }

    public IReadOnlyList<RunwayMovement> Movements => _movements;

    public void Request(MovementRequest request)
    {
        if (request.RequestedAt < _clock)
        {
            throw new ArgumentOutOfRangeException(nameof(request), request.RequestedAt, null);
        }

        _scheduler.Schedule(request.RequestedAt, () => Receive(request));
    }

    public void RunUntil(SimulationTime now)
    {
        _scheduler.RunDueEvents(now);
        _clock = Later(_clock, now);
    }

    private void Receive(MovementRequest request)
    {
        _clock = Later(_clock, request.RequestedAt);
        _waiting.Add(request);
        EnsureDispatchAt(request.RequestedAt);
    }

    private void EnsureDispatchAt(SimulationTime time)
    {
        if (_dispatchTimes.Add(time))
        {
            _scheduler.Schedule(time, () => Dispatch(time));
        }
    }

    private void Dispatch(SimulationTime time)
    {
        _clock = Later(_clock, time);
        _dispatchTimes.Remove(time);

        while (_waiting.Count > 0 && _lanes.Any(lane => lane.IsFreeAt(time)))
        {
            AssignNext(time);
        }

        if (_waiting.Count > 0)
        {
            EnsureDispatchAt(_lanes.Min(lane => lane.FreeFrom));
        }
    }

    private void AssignNext(SimulationTime time)
    {
        var next = NextWaiting();
        var lane = _lanes
            .Where(candidate => candidate.IsFreeAt(time))
            .OrderBy(candidate => StartOn(candidate, next, time))
            .ThenBy(candidate => candidate.Id.Value)
            .First();
        var start = StartOn(lane, next, time);
        var movement = new RunwayMovement(next, lane.Id, start, start.Plus(_timings.OccupancyFor(next.Kind, next.Size)));

        _waiting.Remove(next);
        lane.Last = movement;
        _movements.Add(movement);
        _onAssigned(movement);
    }

    private MovementRequest NextWaiting() =>
        _waiting
            .OrderBy(request => request.Kind)
            .ThenBy(request => request.RequestedAt)
            .ThenBy(request => request.Flight.Value)
            .First();

    private SimulationTime StartOn(RunwayLane lane, MovementRequest next, SimulationTime time) =>
        lane.Last is { } previous ? Later(time, previous.Start.Plus(GapAfter(previous, next))) : time;

    private SimulationTime GapAfter(RunwayMovement previous, MovementRequest next)
    {
        var gap = Later(
            _timings.OccupancyFor(previous.Request.Kind, previous.Request.Size),
            WakeSeparationTable.MinimumGap(previous.Request.Size, next.Size));

        return previous.Request.Kind == MovementKind.Arrival && next.Kind == MovementKind.Arrival
            ? Later(gap, _timings.ApproachSpacing)
            : gap;
    }

    private static SimulationTime Later(SimulationTime first, SimulationTime second) =>
        first >= second ? first : second;
}
