using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public static class SimulationPace
{
    public const int GameSecondsPerRealSecond = 60;

    public const int MaxTicksPerFrame = GameSecondsPerRealSecond * (int)GameSpeed.Fastest;

    public static SimulationTime TickLength => SimulationTime.FromSeconds(1);
}
