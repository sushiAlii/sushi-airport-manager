using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal sealed class FlightTimeline
{
    private readonly IReadOnlyList<ReplayStage> _stages;

    public FlightTimeline(Flight flight, FlightOutcome outcome, IReadOnlyList<ReplayStage> stages)
    {
        Flight = flight;
        Outcome = outcome;
        _stages = stages;
    }

    public Flight Flight { get; }

    public FlightOutcome Outcome { get; }

    public SimulationTime Entry => _stages[0].From;

    public SimulationTime Exit => _stages[^1].Until;

    public ReplayStage? StageAt(SimulationTime time)
    {
        for (var index = 0; index < _stages.Count; index++)
        {
            if (_stages[index].Contains(time))
            {
                return _stages[index];
            }
        }

        return null;
    }
}
