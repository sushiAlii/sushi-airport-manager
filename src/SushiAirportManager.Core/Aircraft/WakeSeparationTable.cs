using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Aircraft;

public static class WakeSeparationTable
{
    private const double BaselineSeconds = 60;
    private const double StandardWakeSeconds = 120;
    private const double SuperWakeSeconds = 180;

    public static SimulationTime MinimumGap(AircraftSizeClass leader, AircraftSizeClass follower) =>
        SimulationTime.FromSeconds(SecondsBetween(leader, follower));

    private static double SecondsBetween(AircraftSizeClass leader, AircraftSizeClass follower) =>
        (leader, follower) switch
        {
            (AircraftSizeClass.Super, AircraftSizeClass.Heavy) => StandardWakeSeconds,
            (AircraftSizeClass.Super, AircraftSizeClass.Medium or AircraftSizeClass.Light) => SuperWakeSeconds,
            (AircraftSizeClass.Heavy, AircraftSizeClass.Medium or AircraftSizeClass.Light) => StandardWakeSeconds,
            (AircraftSizeClass.Medium, AircraftSizeClass.Light) => StandardWakeSeconds,
            _ => BaselineSeconds,
        };
}
