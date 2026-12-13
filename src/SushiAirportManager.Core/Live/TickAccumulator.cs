namespace SushiAirportManager.Core.Live;

public sealed class TickAccumulator
{
    private const long MicrosecondsPerSecond = 1_000_000;

    private long _carriedGameMicroseconds;

    public TickBatch Consume(double realSeconds, GameSpeed speed)
    {
        if (!double.IsFinite(realSeconds) || realSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(realSeconds), realSeconds, "A frame cannot be negative, infinite or not a number.");
        }

        var realMicroseconds = (long)Math.Round(Math.Min(realSeconds, SimulationPace.MaxFrameSeconds) * MicrosecondsPerSecond);

        _carriedGameMicroseconds += realMicroseconds * SimulationPace.GameSecondsPerRealSecond * (int)speed;

        var due = _carriedGameMicroseconds / MicrosecondsPerSecond;
        var ticks = (int)Math.Min(due, SimulationPace.MaxTicksPerFrame);

        _carriedGameMicroseconds %= MicrosecondsPerSecond;

        return new TickBatch(ticks, due - ticks, EffectiveSpeedOf(ticks, realSeconds));
    }

    private static double EffectiveSpeedOf(int ticks, double realSeconds) =>
        realSeconds > 0 ? ticks / (realSeconds * SimulationPace.GameSecondsPerRealSecond) : 0;
}
