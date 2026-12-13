using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Game.Playback;

public sealed class ReplayPlayer
{
    public ReplayPlayer(DayResult result)
    {
        Result = result;
        Clock = result.Replay.NewClock();
    }

    public DayResult Result { get; }

    public ReplayClock Clock { get; }

    public ReplaySnapshot Snapshot() => Result.Replay.At(Clock.Now);
}
