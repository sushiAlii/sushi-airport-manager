using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Aircraft;

public static class WakeSeparationTable
{
    private const double BaselineSeconds = 60;
    private const double HeavyLeaderSeconds = 120;
    private const double SuperLeaderSeconds = 180;

    public static SimulationTime MinimumGap(AircraftSizeClass leader, AircraftSizeClass follower) =>
        SimulationTime.FromSeconds(SecondsBetween(leader, follower));

    private static double SecondsBetween(AircraftSizeClass leader, AircraftSizeClass follower) =>
        (leader, follower) switch
        {
            (AircraftSizeClass.Super, AircraftSizeClass.Heavy) => HeavyLeaderSeconds,
            (AircraftSizeClass.Super, AircraftSizeClass.Medium or AircraftSizeClass.Light) => SuperLeaderSeconds,
            (AircraftSizeClass.Heavy, AircraftSizeClass.Medium or AircraftSizeClass.Light) => HeavyLeaderSeconds,
            (AircraftSizeClass.Medium, AircraftSizeClass.Light) => HeavyLeaderSeconds,
            _ => BaselineSeconds,
        };
}
