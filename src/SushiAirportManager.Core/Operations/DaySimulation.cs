using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed class DaySimulation
{
    private readonly Airfield _airfield;
    private readonly DayRules _rules;
    private readonly EventScheduler _scheduler;
    private readonly RunwaySimulation _runway;
    private readonly Dictionary<FlightId, FlightProgress> _progress;
    private readonly List<FlightId> _outcomeOrder;
    private readonly Dictionary<GateId, Gate> _gates;
    private readonly Dictionary<RunwayId, Runway> _runways;
    private readonly GateBoard _board;

    public DaySimulation(Schedule schedule, DayRules rules, ulong seed)
        : this(schedule, rules, flight => FlightLuck.Draw(rules, seed, flight))
    {
    }

    public DaySimulation(Schedule schedule, DayRules rules, Func<Flight, FlightLuck> luckOf)
    {
        _airfield = schedule.Airfield;
        _rules = rules;
        _gates = _airfield.Gates.ToDictionary(gate => gate.Id);
        _runways = _airfield.Runways.ToDictionary(runway => runway.Id);
        _board = new GateBoard(_airfield.Gates);
        _scheduler = new EventScheduler(Dispatch);
        _runway = new RunwaySimulation(_airfield, rules.Runway, OnRunwayAssigned, _scheduler);
        _progress = schedule.Flights.ToDictionary(flight => flight.Id, flight => new FlightProgress(flight, luckOf(flight)));
        _outcomeOrder = [.. schedule.Flights.Select(flight => flight.Id).OrderBy(id => id.Value)];

        foreach (var flight in schedule.Flights)
        {
            ScheduleApproach(_progress[flight.Id]);
        }
    }

    public IReadOnlyList<FlightOutcome> Outcomes => [.. _outcomeOrder.Select(id => _progress[id].ToOutcome())];

    public IReadOnlyList<RunwayMovement> RunwayMovements => _runway.Movements;

    public void RunUntil(SimulationTime now) => _scheduler.RunDueEvents(now);

    public void RunToEnd() => _scheduler.RunDueEvents(new SimulationTime(long.MaxValue));

    private void Dispatch(SimulationEvent simulationEvent, SimulationTime at)
    {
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

    private void ScheduleApproach(FlightProgress progress)
    {
        var flight = progress.Flight;
        var lead = NearestRunwayTime(_gates[flight.Gate]).Plus(_rules.Runway.OccupancyFor(MovementKind.Arrival, flight.Size));
        var requestAt = SimulationTime.Max(
            SimulationTime.Zero,
            flight.Arrival.Minus(lead).Plus(progress.Luck.InboundLateness));

        progress.ArrivalRequestedAt = requestAt;
        progress.ApproachEvent = _scheduler.Schedule(requestAt, new ApproachBegins(flight.Id));
        progress.FuelLimitEvent = _scheduler.Schedule(requestAt.Plus(_rules.MaxHolding), new FuelLimitReached(flight.Id));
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
        _board.OccupyUntil(gate, progress.Flight.Id, releasedAt);
        _scheduler.Schedule(offBlockAt, new PushbackDue(progress.Flight.Id));
        _scheduler.Schedule(releasedAt, new GateReleased(gate, progress.Flight.Id));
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
        progress.DepartureRequestedAt = requestAt;
        _runway.Request(new MovementRequest(flight.Id, MovementKind.Departure, flight.Size, requestAt));
    }

    private static void TakeOff(FlightProgress progress, RunwayMovement movement)
    {
        progress.Takeoff = movement.Start;
        progress.Status = FlightStatus.Departed;
    }

    private SimulationTime NearestRunwayTime(Gate gate) =>
        _airfield.Runways
            .Select(runway => _airfield.ShortestTaxiTime(runway.ThresholdNode, gate.StandNode))
            .OfType<SimulationTime>()
            .Min();

    private SimulationTime RequireTaxiTime(TaxiNodeId from, TaxiNodeId to) =>
        _airfield.ShortestTaxiTime(from, to)
        ?? throw new InvalidOperationException($"The taxi network has no route from node {from.Value} to node {to.Value}.");
}
