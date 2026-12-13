using System.Globalization;
using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Flights;

public static class ScheduleIssueText
{
    private const double SecondsPerMinute = 60;

    public static IReadOnlyList<FlightId> FlightsOf(ScheduleIssue issue) => issue switch
    {
        DuplicateFlight duplicate => [duplicate.Flight],
        UndefinedSizeClass undefined => [undefined.Flight],
        UnknownGate unknown => [unknown.Flight],
        SizeExceedsGate exceeds => [exceeds.Flight],
        DepartureTooSoon tooSoon => [tooSoon.Flight],
        GateOverlap overlap => [overlap.First, overlap.Second],
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown schedule issue."),
    };

    public static string Describe(ScheduleIssue issue, Airfield airfield) => issue switch
    {
        DuplicateFlight duplicate => $"Flight {duplicate.Flight.Value} appears more than once.",
        UndefinedSizeClass undefined => $"Flight {undefined.Flight.Value} has no valid aircraft size.",
        UnknownGate unknown => $"Flight {unknown.Flight.Value} uses a gate that does not exist.",
        SizeExceedsGate exceeds =>
            $"Flight {exceeds.Flight.Value} is {exceeds.Size} but gate {GateName(airfield, exceeds.Gate)} takes at most {exceeds.GateMaximum}.",
        DepartureTooSoon tooSoon => string.Create(
            CultureInfo.InvariantCulture,
            $"Flight {tooSoon.Flight.Value} needs at least {tooSoon.RequiredTurnaround.TotalSeconds / SecondsPerMinute:0} minutes between arrival and departure."),
        GateOverlap overlap =>
            $"Flights {overlap.First.Value} and {overlap.Second.Value} overlap at gate {GateName(airfield, overlap.Gate)}.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown schedule issue."),
    };

    private static string GateName(Airfield airfield, GateId id) =>
        airfield.Gates.FirstOrDefault(gate => gate.Id == id)?.Name ?? $"#{id.Value}";
}
