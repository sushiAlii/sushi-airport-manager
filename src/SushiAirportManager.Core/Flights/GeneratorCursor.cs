using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public readonly record struct GeneratorCursor(SimulationDay NextDay)
{
    public static GeneratorCursor Start => new(new SimulationDay(0));
}
