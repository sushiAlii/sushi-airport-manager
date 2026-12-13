using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Runways;

public sealed class RunwaySimulation
{
    private readonly EventScheduler _scheduler;
    private readonly RunwayTimings _timings;
    private readonly Action<RunwayMovement> _onAssigned;
    private readonly List<RunwayLane> _lanes;
    private readonly List<MovementRequest> _waiting = [];
    private readonly HashSet<SimulationTime> _dispatchTimes = [];
    private readonly List<RunwayMovement> _movements = [];
    private SimulationTime _clock = SimulationTime.Zero;

    public RunwaySimulation(Airfield airfield, RunwayTimings timings, Action<RunwayMovement> onAssigned)
    {
        _scheduler = new EventScheduler(Handle);
        _timings = timings;
        _onAssigned = onAssigned;
        _lanes = LanesOf(airfield);
    }

    public RunwaySimulation(
        Airfield airfield,
        RunwayTimings timings,
        Action<RunwayMovement> onAssigned,
        EventScheduler scheduler)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        _scheduler = scheduler;
        _timings = timings;
        _onAssigned = onAssigned;
        _lanes = LanesOf(airfield);
    }

    public IReadOnlyList<RunwayMovement> Movements => _movements;

    public IReadOnlyList<FlightId> WaitingFor(MovementKind kind) =>
        [
            .. _waiting
                .Where(request => request.Kind == kind)
                .OrderBy(request => request.RequestedAt)
                .ThenBy(request => request.Flight.Value)
                .Select(request => request.Flight),
        ];

    public void Request(MovementRequest request)
    {
        if (request.RequestedAt < _clock)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.RequestedAt,
                "A request cannot be earlier than the simulation clock.");
        }

        _scheduler.Schedule(request.RequestedAt, new MovementRequested(request));
    }

    public void Handle(SimulationEvent simulationEvent, SimulationTime at)
    {
        switch (simulationEvent)
        {
            case MovementRequested requested:
                Receive(requested.Request);
                break;
            case RunwayDispatchDue:
                Dispatch(at);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(simulationEvent), simulationEvent, "Not a runway event.");
        }
    }

    public void RunUntil(SimulationTime now)
    {
        _scheduler.RunDueEvents(now);
        _clock = Later(_clock, now);
    }

    public bool Withdraw(FlightId flight, MovementKind kind, SimulationTime now)
    {
        var waiting = _waiting.Find(request => request.Flight == flight && request.Kind == kind);

        if (waiting is null)
        {
            return false;
        }

        _waiting.Remove(waiting);
        _clock = Later(_clock, now);
        EnsureDispatchAt(now);
        return true;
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
            _scheduler.Schedule(time, new RunwayDispatchDue());
        }
    }

    private void Dispatch(SimulationTime time)
    {
        _clock = Later(_clock, time);
        _dispatchTimes.Remove(time);

        while (_waiting.Count > 0)
        {
            var next = NextWaiting();
            var (lane, start) = EarliestStartFor(next, time);

            if (start > time)
            {
                EnsureDispatchAt(start);
                return;
            }

            Assign(next, lane, start);
        }
    }

    private void Assign(MovementRequest request, RunwayLane lane, SimulationTime start)
    {
        var movement = new RunwayMovement(
            request,
            lane.Id,
            start,
            start.Plus(_timings.OccupancyFor(request.Kind, request.Size)));

        _waiting.Remove(request);
        lane.Last = movement;
        _movements.Add(movement);
        _onAssigned(movement);
    }

    private (RunwayLane Lane, SimulationTime Start) EarliestStartFor(MovementRequest request, SimulationTime time) =>
        _lanes
            .Select(lane => (Lane: lane, Start: StartOn(lane, request, time)))
            .OrderBy(option => option.Start)
            .ThenBy(option => option.Lane.Id.Value)
            .First();

    private MovementRequest NextWaiting() =>
        _waiting.MinBy(request => (PriorityOf(request), request.RequestedAt, request.Flight.Value))!;

    private static int PriorityOf(MovementRequest request) =>
        request.Kind == MovementKind.Arrival ? 0 : 1;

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

    private static List<RunwayLane> LanesOf(Airfield airfield) =>
        [.. airfield.Runways.OrderBy(runway => runway.Id.Value).Select(runway => new RunwayLane(runway.Id))];

    private static SimulationTime Later(SimulationTime first, SimulationTime second) =>
        first >= second ? first : second;
}
