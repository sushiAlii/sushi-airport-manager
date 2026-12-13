using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

public sealed class DayReplay
{
    private readonly IReadOnlyList<FlightTimeline> _timelines;

    private DayReplay(IReadOnlyList<FlightTimeline> timelines)
    {
        _timelines = timelines;
        Start = timelines.Count == 0 ? SimulationTime.Zero : timelines.Min(timeline => timeline.Entry);
        End = timelines.Count == 0 ? SimulationTime.Zero : timelines.Max(timeline => timeline.Exit);
    }

    public SimulationTime Start { get; }

    public SimulationTime End { get; }

    public static DayReplay From(
        Schedule schedule,
        IReadOnlyList<FlightOutcome> outcomes,
        IReadOnlyList<RunwayMovement> movements)
    {
        var builder = new TimelineBuilder(schedule, movements);

        return new DayReplay([.. outcomes.Select(builder.Build)]);
    }

    public ReplayClock NewClock() => new(Start, End);

    public ReplaySnapshot At(SimulationTime time)
    {
        var onTheAirfield = FlightsOnTheAirfieldAt(time);
        var markers = new List<FlightMarker>(onTheAirfield.Count);

        foreach (var flight in onTheAirfield)
        {
            markers.Add(MarkerFor(flight, QueuePositionOf(flight, onTheAirfield), time));
        }

        return new ReplaySnapshot(time, markers, QueueCounts.Of(markers));
    }

    private List<ActiveFlight> FlightsOnTheAirfieldAt(SimulationTime time)
    {
        var active = new List<ActiveFlight>();

        foreach (var timeline in _timelines)
        {
            if (timeline.StageAt(time) is { } stage)
            {
                active.Add(new ActiveFlight(timeline.Flight, timeline.Outcome, stage));
            }
        }

        return active;
    }

    private static FlightMarker MarkerFor(ActiveFlight flight, int queuePosition, SimulationTime time) =>
        new(
            flight.Flight.Id,
            flight.Flight.Airline,
            flight.Flight.Size,
            flight.Stage.Placement,
            flight.Stage.PositionAt(time),
            flight.Stage.Runway,
            queuePosition,
            FlightLateness.At(flight.Outcome, time));

    private static int QueuePositionOf(ActiveFlight flight, List<ActiveFlight> everyone)
    {
        if (!IsQueue(flight.Stage.Placement))
        {
            return 0;
        }

        var ahead = 0;

        foreach (var other in everyone)
        {
            if (WaitsInTheSameQueue(other, flight) && LeavesBefore(other, flight))
            {
                ahead++;
            }
        }

        return ahead;
    }

    private static bool IsQueue(Placement placement) =>
        placement is Placement.Airborne or Placement.WaitingAtStand or Placement.QueuedForTakeoff;

    private static bool WaitsInTheSameQueue(ActiveFlight first, ActiveFlight second) =>
        first.Stage.Placement == second.Stage.Placement && first.Stage.Node == second.Stage.Node;

    private static bool LeavesBefore(ActiveFlight first, ActiveFlight second) =>
        first.Stage.Until < second.Stage.Until
        || (first.Stage.Until == second.Stage.Until && first.Outcome.Flight.Value < second.Outcome.Flight.Value);

    private sealed record ActiveFlight(Flight Flight, FlightOutcome Outcome, ReplayStage Stage);
}
