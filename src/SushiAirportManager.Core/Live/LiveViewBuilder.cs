using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

internal sealed class LiveViewBuilder(Airfield airfield)
{
    private static readonly SimulationTime _open = new(long.MaxValue);

    private readonly AirfieldRoutes _routes = new(airfield);

    public ReplaySnapshot Build(SimulationTime time, IReadOnlyList<LiveFlight> flights, WaitingOrder waiting)
    {
        var markers = new List<FlightMarker>(flights.Count);

        foreach (var flight in flights)
        {
            if (StageOf(flight, time) is { } stage)
            {
                markers.Add(new FlightMarker(
                    flight.Flight.Id,
                    flight.Flight.Airline,
                    flight.Flight.Size,
                    stage.Placement,
                    stage.PositionAt(time),
                    stage.Runway,
                    QueuePositionOf(flight, stage, waiting, flights),
                    FlightLateness.At(flight.Outcome, time)));
            }
        }

        return new ReplaySnapshot(time, markers, QueueCounts.Of(markers));
    }

    private ReplayStage? StageOf(LiveFlight flight, SimulationTime time) =>
        flight switch
        {
            { Departure: { } departure } => TakingOff(departure, time),
            { Outcome: { DepartureRequested: { } requested, OffBlock: { } offBlock, ActualGate: { } gate } } =>
                AfterPushback(gate, offBlock, requested, time),
            { Outcome: { InBlock: { } inBlock, ActualGate: { } gate } } =>
                new ReplayStage(Placement.AtGate, inBlock, _open, StandOf(gate)),
            { Outcome: { GateAssigned: { } assigned, ActualGate: { } gate, PlannedGate: var planned } } =>
                new ReplayStage(Placement.Taxiing, assigned, _open, StandOf(planned), _routes.RouteBetween(StandOf(planned), StandOf(gate))),
            { Outcome: { StandReached: { } reached, PlannedGate: var planned } } =>
                new ReplayStage(Placement.WaitingAtStand, reached, _open, StandOf(planned)),
            { Arrival: { } arrival } => AfterLanding(arrival, flight.Outcome.PlannedGate, time),
            _ => new ReplayStage(
                Placement.Airborne,
                flight.Outcome.ArrivalRequested,
                _open,
                _routes.NearestThreshold(StandOf(flight.Outcome.PlannedGate))),
        };

    private ReplayStage? TakingOff(RunwayMovement departure, SimulationTime time) =>
        time < departure.Vacated
            ? new ReplayStage(
                Placement.TakingOff,
                departure.Start,
                departure.Vacated,
                _routes.Runways[departure.Runway].ThresholdNode,
                Runway: departure.Runway)
            : null;

    private ReplayStage AfterPushback(GateId gate, SimulationTime offBlock, SimulationTime requested, SimulationTime time)
    {
        var stand = StandOf(gate);
        var threshold = _routes.NearestThreshold(stand);

        return time < requested
            ? new ReplayStage(Placement.Taxiing, offBlock, requested, stand, _routes.RouteBetween(stand, threshold))
            : new ReplayStage(Placement.QueuedForTakeoff, requested, _open, threshold);
    }

    private ReplayStage AfterLanding(RunwayMovement arrival, GateId planned, SimulationTime time)
    {
        var threshold = _routes.Runways[arrival.Runway].ThresholdNode;

        return time < arrival.Vacated
            ? new ReplayStage(Placement.Landing, arrival.Start, arrival.Vacated, threshold, Runway: arrival.Runway)
            : new ReplayStage(Placement.Taxiing, arrival.Vacated, _open, threshold, _routes.RouteBetween(threshold, StandOf(planned)));
    }

    private TaxiNodeId StandOf(GateId gate) => _routes.Gates[gate].StandNode;

    private int QueuePositionOf(LiveFlight flight, ReplayStage stage, WaitingOrder waiting, IReadOnlyList<LiveFlight> flights) =>
        stage.Placement switch
        {
            Placement.Airborne => IndexOf(waiting.Arrivals, flight.Flight.Id),
            Placement.QueuedForTakeoff => IndexOf(waiting.Departures, flight.Flight.Id),
            Placement.WaitingAtStand => HoldersAheadAtTheSameStand(flight, waiting, flights),
            _ => 0,
        };

    private int HoldersAheadAtTheSameStand(LiveFlight flight, WaitingOrder waiting, IReadOnlyList<LiveFlight> flights)
    {
        var stand = StandOf(flight.Outcome.PlannedGate);
        var ahead = 0;

        foreach (var holder in waiting.ForGates)
        {
            if (holder == flight.Flight.Id)
            {
                return ahead;
            }

            if (StandOf(PlannedGateOf(holder, flights)) == stand)
            {
                ahead++;
            }
        }

        return ahead;
    }

    private static GateId PlannedGateOf(FlightId holder, IReadOnlyList<LiveFlight> flights)
    {
        foreach (var candidate in flights)
        {
            if (candidate.Flight.Id == holder)
            {
                return candidate.Outcome.PlannedGate;
            }
        }

        throw new InvalidOperationException($"Flight {holder.Value} is waiting for a gate but is not on the airfield.");
    }

    private static int IndexOf(IReadOnlyList<FlightId> queue, FlightId flight)
    {
        for (var index = 0; index < queue.Count; index++)
        {
            if (queue[index] == flight)
            {
                return index;
            }
        }

        return 0;
    }
}
