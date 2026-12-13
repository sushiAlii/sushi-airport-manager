using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed record FlightOutcome(
    FlightId Flight,
    FlightStatus Status,
    GateId PlannedGate,
    GateId? ActualGate,
    SimulationTime ScheduledArrival,
    SimulationTime ScheduledDeparture,
    SimulationTime? Landing,
    SimulationTime? InBlock,
    SimulationTime? OffBlock,
    SimulationTime? Takeoff,
    IReadOnlyList<DelaySegment> Delays,
    SimulationTime ArrivalRequested = default,
    SimulationTime? StandReached = null,
    SimulationTime? GateAssigned = null,
    SimulationTime? DepartureRequested = null,
    SimulationTime? DivertedAt = null)
{
    public SimulationTime? ArrivalDelay => DelayPast(InBlock, ScheduledArrival);

    public SimulationTime? DepartureDelay => DelayPast(OffBlock, ScheduledDeparture);

    private static SimulationTime? DelayPast(SimulationTime? actual, SimulationTime scheduled) =>
        actual is { } time ? SimulationTime.Max(SimulationTime.Zero, time.Minus(scheduled)) : null;
}
