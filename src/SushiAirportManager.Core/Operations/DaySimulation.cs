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
    private readonly EventScheduler _scheduler = new();
    private readonly RunwaySimulation _runway;
    private readonly Dictionary<FlightId, FlightProgress> _progress;
    private readonly Dictionary<GateId, Gate> _gates;
    private readonly Dictionary<RunwayId, Runway> _runways;

    public DaySimulation(Schedule schedule, DayRules rules, ulong seed)
    {
        _airfield = schedule.Airfield;
        _rules = rules;
        _gates = _airfield.Gates.ToDictionary(gate => gate.Id);
        _runways = _airfield.Runways.ToDictionary(runway => runway.Id);
        _runway = new RunwaySimulation(_airfield, rules.Runway, OnRunwayAssigned, _scheduler);
        _progress = schedule.Flights.ToDictionary(
            flight => flight.Id,
            flight => new FlightProgress(flight, FlightLuck.Draw(rules, seed, flight)));

        foreach (var progress in _progress.Values)
        {
            RequestArrival(progress);
        }
    }

    public IReadOnlyList<FlightOutcome> Outcomes =>
        [.. _progress.Values.OrderBy(progress => progress.Flight.Id.Value).Select(progress => progress.ToOutcome())];

    public void RunUntil(SimulationTime now) => _scheduler.RunDueEvents(now);

    public void RunToEnd() => _scheduler.RunDueEvents(new SimulationTime(long.MaxValue));

    private void RequestArrival(FlightProgress progress)
    {
        var flight = progress.Flight;
        var lead = NearestRunwayTime(_gates[flight.Gate]).Plus(_rules.Runway.OccupancyFor(MovementKind.Arrival, flight.Size));
        var requestAt = SimulationTime.Max(
            SimulationTime.Zero,
            flight.Arrival.Minus(lead).Plus(progress.Luck.InboundLateness));

        progress.ArrivalRequestedAt = requestAt;
        _runway.Request(new MovementRequest(flight.Id, MovementKind.Arrival, flight.Size, requestAt));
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
        var gate = _gates[progress.Flight.Gate];
        var taxiIn = RequireTaxiTime(_runways[movement.Runway].ThresholdNode, gate.StandNode);
        var inBlockAt = movement.Vacated.Plus(taxiIn);

        progress.Landing = movement.Start;
        progress.Gate = gate.Id;
        _scheduler.Schedule(inBlockAt, () => ArriveAtGate(progress, inBlockAt));
    }

    private void ArriveAtGate(FlightProgress progress, SimulationTime time)
    {
        var offBlockAt = SimulationTime.Max(progress.Flight.Departure, time.Plus(progress.Luck.ActualTurnaround));

        progress.InBlock = time;
        progress.Status = FlightStatus.AtGate;
        _scheduler.Schedule(offBlockAt, () => PushBack(progress, offBlockAt));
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
