using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal static class TestAirports
{
    public const ulong Seed = 5;

    public static AirportSimulation Rush(bool calm = true, SimulationTime? startAt = null) =>
        new(SampleTimetables.MorningRush(), calm ? DayRules.Calm : DayRules.Default, Seed, startAt ?? SimulationTime.Zero);

    public static void RunFor(AirportSimulation airport, int frames, double frameSeconds = 1.0)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            airport.Advance(frameSeconds);
        }
    }
}
