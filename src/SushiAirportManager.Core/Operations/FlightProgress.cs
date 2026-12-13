using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

internal sealed class FlightProgress(Flight flight, FlightLuck luck)
{
    public Flight Flight { get; } = flight;

    public FlightLuck Luck { get; } = luck;

    public FlightStatus Status { get; set; } = FlightStatus.Scheduled;

    public RunwayMovement? ArrivalMovement { get; set; }

    public RunwayMovement? DepartureMovement { get; set; }

    public EventId ApproachEvent { get; set; }

    public EventId FuelLimitEvent { get; set; }

    public GateId? Gate { get; set; }

    public SimulationTime ArrivalRequestedAt { get; set; }

    public SimulationTime? HoldStartedAt { get; set; }

    public SimulationTime? DivertedAt { get; set; }

    public SimulationTime GateWait { get; set; }

    public SimulationTime? Landing { get; set; }

    public SimulationTime? StandReachedAt { get; set; }

    public SimulationTime? GateAssignedAt { get; set; }

    public SimulationTime? InBlock { get; set; }

    public SimulationTime? OffBlock { get; set; }

    public SimulationTime? DepartureRequestedAt { get; set; }

    public SimulationTime? Takeoff { get; set; }

    public FlightOutcome ToOutcome() =>
        new(
            Flight.Id,
            Status,
            Flight.Gate,
            Gate,
            Flight.Arrival,
            Flight.Departure,
            Landing,
            InBlock,
            OffBlock,
            Takeoff,
            [.. Segments().Where(segment => segment.Duration > SimulationTime.Zero)],
            ArrivalRequestedAt,
            StandReachedAt,
            GateAssignedAt,
            DepartureRequestedAt,
            DivertedAt);

    private IEnumerable<DelaySegment> Segments()
    {
        yield return new DelaySegment(DelayCause.InboundLate, Luck.InboundLateness);

        if ((Landing ?? DivertedAt) is { } airborneUntil)
        {
            yield return new DelaySegment(DelayCause.AirborneHolding, airborneUntil.Minus(ArrivalRequestedAt));
        }

        yield return new DelaySegment(DelayCause.GateWait, GateWait);

        if (InBlock is { } inBlock && OffBlock is { } offBlock)
        {
            var turnaroundMet = inBlock.Plus(Turnaround.MinimumFor(Flight.Size));
            var heldByInbound = SimulationTime.Max(SimulationTime.Zero, Earlier(offBlock, turnaroundMet).Minus(Flight.Departure));
            var totalDelay = SimulationTime.Max(SimulationTime.Zero, offBlock.Minus(Flight.Departure));

            yield return new DelaySegment(DelayCause.Reactionary, heldByInbound);
            yield return new DelaySegment(DelayCause.TurnaroundOverrun, totalDelay.Minus(heldByInbound));
        }

        if (Takeoff is { } takeoff && DepartureRequestedAt is { } requestedAt)
        {
            yield return new DelaySegment(DelayCause.RunwayQueue, takeoff.Minus(requestedAt));
        }
    }

    private static SimulationTime Earlier(SimulationTime first, SimulationTime second) =>
        first <= second ? first : second;
}
