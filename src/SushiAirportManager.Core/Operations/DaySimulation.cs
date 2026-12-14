using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed class DaySimulation
{
    private static readonly Comparer<FlightId> _byId = Comparer<FlightId>.Create((left, right) => left.Value.CompareTo(right.Value));

    private readonly DayRules _rules;
    private readonly Func<Flight, FlightLuck> _luckOf;
    private readonly EventScheduler _scheduler;
    private readonly RunwaySimulation _runway;
    private readonly Dictionary<FlightId, FlightProgress> _progress = [];
    private readonly List<FlightId> _outcomeOrder = [];
    private readonly Dictionary<GateId, Gate> _gates;
    private readonly Dictionary<RunwayId, Runway> _runways;
    private readonly GateBoard _board;
    private readonly List<FlightMilestone> _milestones = [];
    private Airfield _airfield;
    private SimulationTime _now = SimulationTime.Zero;

    public DaySimulation(Schedule schedule, DayRules rules, ulong seed)
        : this(schedule, rules, flight => FlightLuck.Draw(rules, seed, flight))
    {
    }

    public DaySimulation(Schedule schedule, DayRules rules, Func<Flight, FlightLuck> luckOf)
    {
        _airfield = schedule.Airfield;
        _rules = rules;
        _luckOf = luckOf;
        _gates = _airfield.Gates.ToDictionary(gate => gate.Id);
        _runways = _airfield.Runways.ToDictionary(runway => runway.Id);
        _board = new GateBoard(_airfield.Gates);
        _scheduler = new EventScheduler(Dispatch);
        _runway = new RunwaySimulation(_airfield, rules.Runway, OnRunwayAssigned, _scheduler);

        foreach (var flight in schedule.Flights)
        {
            Add(flight);
        }
    }

    public IReadOnlyList<FlightOutcome> Outcomes => [.. _outcomeOrder.Select(id => _progress[id].ToOutcome())];

    public IReadOnlyList<RunwayMovement> RunwayMovements => _runway.Movements;

    public IReadOnlyList<FlightMilestone> Milestones => _milestones;

    public int FlightCount => _progress.Count;

    public IReadOnlyList<FlightId> ScheduledFlights =>
        [.. _outcomeOrder.Where(id => _progress[id].Status == FlightStatus.Scheduled)];

    public SimulationTime Now => _now;

    public bool Contains(FlightId flight) => _progress.ContainsKey(flight);

    public IReadOnlyList<LiveFlight> LiveFlights() =>
        [
            .. _outcomeOrder
                .Select(id => _progress[id])
                .Where(progress => progress.Status is not (FlightStatus.Scheduled or FlightStatus.Diverted))
                .Select(progress => new LiveFlight(progress.Flight, progress.ToOutcome(), progress.ArrivalMovement, progress.DepartureMovement)),
        ];

    public WaitingOrder Waiting() =>
        new(_runway.WaitingFor(MovementKind.Arrival), _runway.WaitingFor(MovementKind.Departure), _board.HoldOrder);

    public Flight FlightOf(FlightId flight) =>
        _progress.TryGetValue(flight, out var progress)
            ? progress.Flight
            : throw new ArgumentException($"Flight {flight.Value} is not in the simulation.", nameof(flight));

    public FlightOutcome OutcomeOf(FlightId flight) =>
        _progress.TryGetValue(flight, out var progress)
            ? progress.ToOutcome()
            : throw new ArgumentException($"Flight {flight.Value} is not in the simulation.", nameof(flight));

    public int DiscardFinished()
    {
        var finished = _outcomeOrder.Where(id => IsFinished(_progress[id])).ToHashSet();

        foreach (var id in finished)
        {
            var progress = _progress[id];

            _scheduler.Cancel(progress.ApproachEvent);
            _scheduler.Cancel(progress.FuelLimitEvent);
            _progress.Remove(id);
        }

        _outcomeOrder.RemoveAll(finished.Contains);

        return finished.Count;
    }

    public SimulationTime ApproachTimeOf(Flight flight)
    {
        RequireKnownGate(flight);

        return ApproachTimeOf(flight, _luckOf(flight));
    }

    public void Add(Flight flight)
    {
        if (_progress.ContainsKey(flight.Id))
        {
            throw new ArgumentException($"Flight {flight.Id.Value} is already in the simulation.", nameof(flight));
        }

        RequireKnownGate(flight);

        var progress = new FlightProgress(flight, _luckOf(flight));
        var approachAt = ApproachTimeOf(flight, progress.Luck);

        if (approachAt < _now)
        {
            throw new InvalidOperationException(
                $"Flight {flight.Id.Value} would begin its approach at {approachAt.Milliseconds} ms, before the simulation's {_now.Milliseconds} ms.");
        }

        _progress.Add(flight.Id, progress);
        _outcomeOrder.Insert(~_outcomeOrder.BinarySearch(flight.Id, _byId), flight.Id);
        ScheduleApproach(progress, approachAt);
    }

    public void GrowTo(Airfield grown)
    {
        ArgumentNullException.ThrowIfNull(grown);
        RequireGrowthOnly(grown);

        var added = grown.Gates.Skip(_airfield.Gates.Count).ToList();

        _airfield = grown;

        foreach (var gate in added)
        {
            _gates.Add(gate.Id, gate);
            _board.Add(gate);
            OfferToHolder(gate);
        }
    }

    public bool RemoveScheduled(FlightId flight)
    {
        if (!_progress.TryGetValue(flight, out var progress) || progress.Status != FlightStatus.Scheduled)
        {
            return false;
        }

        _scheduler.Cancel(progress.ApproachEvent);
        _scheduler.Cancel(progress.FuelLimitEvent);
        _progress.Remove(flight);
        _outcomeOrder.Remove(flight);
        return true;
    }

    public void RunUntil(SimulationTime now)
    {
        _scheduler.RunDueEvents(now);
        _now = SimulationTime.Max(_now, now);
    }

    public void RunToEnd() => _scheduler.RunDueEvents(new SimulationTime(long.MaxValue));

    private void Dispatch(SimulationEvent simulationEvent, SimulationTime at)
    {
        _now = SimulationTime.Max(_now, at);

        switch (simulationEvent)
        {
            case MovementRequested or RunwayDispatchDue:
                _runway.Handle(simulationEvent, at);
                break;
            case ApproachBegins approach:
                BeginApproach(_progress[approach.Flight], at);
                break;
            case FuelLimitReached fuel:
                CheckFuel(_progress[fuel.Flight], at);
                break;
            case StandReached stand:
                ReachStand(_progress[stand.Flight], at);
                break;
            case ArrivedAtGate arrived:
                ArriveAtGate(_progress[arrived.Flight], at);
                break;
            case PushbackDue pushback:
                PushBack(_progress[pushback.Flight], at);
                break;
            case GateReleased released:
                ReleaseGate(released.Gate, released.Flight, at);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(simulationEvent), simulationEvent, "Unknown simulation event.");
        }
    }

    private void RequireKnownGate(Flight flight)
    {
        if (!_gates.ContainsKey(flight.Gate))
        {
            throw new ArgumentException(
                $"Flight {flight.Id.Value} uses gate {flight.Gate.Value}, which the airfield does not have.",
                nameof(flight));
        }
    }

    private SimulationTime ApproachTimeOf(Flight flight, FlightLuck luck)
    {
        var lead = NearestRunwayTime(_gates[flight.Gate]).Plus(_rules.Runway.OccupancyFor(MovementKind.Arrival, flight.Size));

        return SimulationTime.Max(SimulationTime.Zero, flight.Arrival.Minus(lead).Plus(luck.InboundLateness));
    }

    private void ScheduleApproach(FlightProgress progress, SimulationTime requestAt)
    {
        var flightId = progress.Flight.Id;

        progress.ArrivalRequestedAt = requestAt;
        progress.ApproachEvent = _scheduler.Schedule(requestAt, new ApproachBegins(flightId));
        progress.FuelLimitEvent = _scheduler.Schedule(requestAt.Plus(_rules.MaxHolding), new FuelLimitReached(flightId));
    }

    private void BeginApproach(FlightProgress progress, SimulationTime at)
    {
        var flight = progress.Flight;

        progress.Status = FlightStatus.Inbound;
        _runway.Handle(
            new MovementRequested(new MovementRequest(flight.Id, MovementKind.Arrival, flight.Size, progress.ArrivalRequestedAt)),
            at);
    }

    private void CheckFuel(FlightProgress progress, SimulationTime time)
    {
        if (progress.Landing is null && _runway.Withdraw(progress.Flight.Id, MovementKind.Arrival, time))
        {
            progress.Status = FlightStatus.Diverted;
            progress.DivertedAt = time;
            Record(progress, MilestoneKind.Diverted, time);
        }
    }

    private void OnRunwayAssigned(RunwayMovement movement)
    {
        var progress = _progress[movement.Request.Flight];

        if (movement.Request.Kind == MovementKind.Arrival)
        {
            Land(progress, movement);
        }
        else
        {
            TakeOff(progress, movement);
        }
    }

    private void Land(FlightProgress progress, RunwayMovement movement)
    {
        var planned = _gates[progress.Flight.Gate];
        var taxiIn = RequireTaxiTime(_runways[movement.Runway].ThresholdNode, planned.StandNode);
        var reachesStandAt = movement.Vacated.Plus(taxiIn);

        progress.Landing = movement.Start;
        progress.ArrivalMovement = movement;
        Record(progress, MilestoneKind.Landed, movement.Start);
        _scheduler.Schedule(reachesStandAt, new StandReached(progress.Flight.Id));
    }

    private void ReachStand(FlightProgress progress, SimulationTime time)
    {
        progress.StandReachedAt = time;

        if (_board.ChooseFor(progress.Flight, time) is { } gate)
        {
            TaxiToGate(progress, gate, time);
            return;
        }

        progress.Status = FlightStatus.HoldingForGate;
        progress.HoldStartedAt = time;
        _board.Hold(progress);
    }

    private void TaxiToGate(FlightProgress progress, Gate gate, SimulationTime from)
    {
        var planned = _gates[progress.Flight.Gate];
        var extraTaxi = gate.Id == planned.Id ? SimulationTime.Zero : RequireTaxiTime(planned.StandNode, gate.StandNode);
        var inBlockAt = from.Plus(extraTaxi);

        progress.Gate = gate.Id;
        progress.GateAssignedAt = from;
        progress.Status = FlightStatus.Inbound;
        _board.Reserve(gate.Id, progress.Flight.Id);
        _scheduler.Schedule(inBlockAt, new ArrivedAtGate(progress.Flight.Id));
    }

    private void ArriveAtGate(FlightProgress progress, SimulationTime time)
    {
        var gate = progress.Gate!.Value;
        var offBlockAt = SimulationTime.Max(progress.Flight.Departure, time.Plus(progress.Luck.ActualTurnaround));
        var releasedAt = offBlockAt.Plus(Schedule.GateReleaseBuffer);

        progress.InBlock = time;
        progress.Status = FlightStatus.AtGate;
        Record(progress, MilestoneKind.InBlock, time);
        _board.OccupyUntil(gate, progress.Flight.Id, releasedAt);
        _scheduler.Schedule(offBlockAt, new PushbackDue(progress.Flight.Id));
        _scheduler.Schedule(releasedAt, new GateReleased(gate, progress.Flight.Id));
    }

    private void RequireGrowthOnly(Airfield grown)
    {
        var keepsEverything = grown.Runways.SequenceEqual(_airfield.Runways)
            && grown.Nodes.Take(_airfield.Nodes.Count).SequenceEqual(_airfield.Nodes)
            && grown.Gates.Take(_airfield.Gates.Count).SequenceEqual(_airfield.Gates)
            && grown.Taxiways.Take(_airfield.Taxiways.Count).SequenceEqual(_airfield.Taxiways);

        if (!keepsEverything)
        {
            throw new ArgumentException("An airfield can only grow: its runways, nodes, gates and taxiways must all stay.", nameof(grown));
        }
    }

    private void OfferToHolder(Gate gate)
    {
        if (_board.TakeHolderFor(gate) is { } holder)
        {
            holder.GateWait = _now.Minus(holder.HoldStartedAt!.Value);
            TaxiToGate(holder, gate, _now);
        }
    }

    private void ReleaseGate(GateId gateId, FlightId leaving, SimulationTime time)
    {
        if (!_board.Vacate(gateId, leaving))
        {
            return;
        }

        var gate = _gates[gateId];

        if (_board.TakeHolderFor(gate) is { } holder)
        {
            holder.GateWait = time.Minus(holder.HoldStartedAt!.Value);
            TaxiToGate(holder, gate, time);
        }
    }

    private void PushBack(FlightProgress progress, SimulationTime time)
    {
        var flight = progress.Flight;
        var requestAt = time.Plus(NearestRunwayTime(_gates[progress.Gate!.Value]));

        progress.OffBlock = time;
        progress.Status = FlightStatus.Outbound;
        Record(progress, MilestoneKind.OffBlock, time);
        progress.DepartureRequestedAt = requestAt;
        _runway.Request(new MovementRequest(flight.Id, MovementKind.Departure, flight.Size, requestAt));
    }

    private void TakeOff(FlightProgress progress, RunwayMovement movement)
    {
        progress.Takeoff = movement.Start;
        progress.Status = FlightStatus.Departed;
        progress.DepartureMovement = movement;
        Record(progress, MilestoneKind.TookOff, movement.Start);
    }

    private bool IsFinished(FlightProgress progress) =>
        progress.Status switch
        {
            FlightStatus.Diverted => true,
            FlightStatus.Departed => progress.DepartureMovement!.Vacated <= _now,
            _ => false,
        };

    private void Record(FlightProgress progress, MilestoneKind kind, SimulationTime at) =>
        _milestones.Add(new FlightMilestone(progress.Flight.Id, kind, at));

    private SimulationTime NearestRunwayTime(Gate gate) =>
        _airfield.Runways
            .Select(runway => _airfield.ShortestTaxiTime(runway.ThresholdNode, gate.StandNode))
            .OfType<SimulationTime>()
            .Min();

    private SimulationTime RequireTaxiTime(TaxiNodeId from, TaxiNodeId to) =>
        _airfield.ShortestTaxiTime(from, to)
        ?? throw new InvalidOperationException($"The taxi network has no route from node {from.Value} to node {to.Value}.");
}
