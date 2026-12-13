using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal sealed class FlightTimeline
{
    private readonly IReadOnlyList<FlightStage> _stages;

    public FlightTimeline(Flight flight, FlightOutcome outcome, IReadOnlyList<FlightStage> stages)
    {
        Flight = flight;
        Outcome = outcome;
        _stages = stages;
    }

    public Flight Flight { get; }

    public FlightOutcome Outcome { get; }

    public SimulationTime Entry => _stages[0].From;

    public SimulationTime Exit => _stages[^1].Until;

    public FlightStage? StageAt(SimulationTime time)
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
