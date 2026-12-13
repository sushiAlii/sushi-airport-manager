using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Aircraft;

public static class Turnaround
{
    public static SimulationTime MinimumFor(AircraftSizeClass size) =>
        SimulationTime.FromSeconds(MinutesFor(size) * 60);

    private static double MinutesFor(AircraftSizeClass size) =>
        size switch
        {
            AircraftSizeClass.Light => 25,
            AircraftSizeClass.Medium => 45,
            AircraftSizeClass.Heavy => 90,
            AircraftSizeClass.Super => 120,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        };
}
