using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Runways;

namespace SushiAirportManager.Core.Tests;

internal sealed class TimelineBuilder
{
    private readonly AirfieldRoutes _routes;
    private readonly Dictionary<FlightId, Flight> _flights;
    private readonly ILookup<FlightId, RunwayMovement> _movements;

    public TimelineBuilder(Schedule schedule, IReadOnlyList<RunwayMovement> movements)
    {
        _routes = new AirfieldRoutes(schedule.Airfield);
        _flights = schedule.Flights.ToDictionary(flight => flight.Id);
        _movements = movements.ToLookup(movement => movement.Request.Flight);
    }

    public FlightTimeline Build(FlightOutcome outcome) =>
        new(FlightOf(outcome), outcome, outcome.Status switch
        {
            FlightStatus.Departed => DepartedStages(outcome),
            FlightStatus.Diverted => DivertedStages(outcome),
            _ => throw new ArgumentException(
                $"Flight {outcome.Flight.Value} has not finished its day (it is {outcome.Status}).",
                nameof(outcome)),
        });

    private Flight FlightOf(FlightOutcome outcome) =>
        _flights.TryGetValue(outcome.Flight, out var flight)
            ? flight
            : throw new ArgumentException($"Flight {outcome.Flight.Value} is not in the schedule.", nameof(outcome));

    private List<ReplayStage> DivertedStages(FlightOutcome outcome)
    {
        var plannedStand = _routes.Gates[outcome.PlannedGate].StandNode;
        var divertedAt = Required(outcome.DivertedAt, outcome);

        return [new ReplayStage(Placement.Airborne, outcome.ArrivalRequested, divertedAt, _routes.NearestThreshold(plannedStand))];
    }

    private List<ReplayStage> DepartedStages(FlightOutcome outcome)
    {
        var arrival = MovementOf(outcome, MovementKind.Arrival);
        var departure = MovementOf(outcome, MovementKind.Departure);
        var arrivalThreshold = _routes.Runways[arrival.Runway].ThresholdNode;
        var plannedStand = _routes.Gates[outcome.PlannedGate].StandNode;
        var actualStand = _routes.Gates[Required(outcome.ActualGate, outcome)].StandNode;
        var departureThreshold = _routes.NearestThreshold(actualStand);
        var standReached = Required(outcome.StandReached, outcome);
        var gateAssigned = Required(outcome.GateAssigned, outcome);
        var inBlock = Required(outcome.InBlock, outcome);
        var offBlock = Required(outcome.OffBlock, outcome);
        var departureRequested = Required(outcome.DepartureRequested, outcome);

        return
        [
            new(Placement.Airborne, outcome.ArrivalRequested, arrival.Start, arrivalThreshold),
            new(Placement.Landing, arrival.Start, arrival.Vacated, arrivalThreshold, Runway: arrival.Runway),
            new(Placement.Taxiing, arrival.Vacated, standReached, arrivalThreshold, _routes.RouteBetween(arrivalThreshold, plannedStand)),
            new(Placement.WaitingAtStand, standReached, gateAssigned, plannedStand),
            new(Placement.Taxiing, gateAssigned, inBlock, plannedStand, _routes.RouteBetween(plannedStand, actualStand)),
            new(Placement.AtGate, inBlock, offBlock, actualStand),
            new(Placement.Taxiing, offBlock, departureRequested, actualStand, _routes.RouteBetween(actualStand, departureThreshold)),
            new(Placement.QueuedForTakeoff, departureRequested, departure.Start, departureThreshold),
            new(
                Placement.TakingOff,
                departure.Start,
                departure.Vacated,
                _routes.Runways[departure.Runway].ThresholdNode,
                Runway: departure.Runway),
        ];
    }

    private RunwayMovement MovementOf(FlightOutcome outcome, MovementKind kind) =>
        _movements[outcome.Flight].SingleOrDefault(movement => movement.Request.Kind == kind)
        ?? throw new ArgumentException(
            $"Flight {outcome.Flight.Value} has no {kind} on the runway, so its day cannot be replayed.",
            nameof(outcome));

    private static T Required<T>(T? value, FlightOutcome outcome)
        where T : struct =>
        value ?? throw new ArgumentException(
            $"Flight {outcome.Flight.Value} has not finished its day (a milestone is missing).",
            nameof(outcome));
}
