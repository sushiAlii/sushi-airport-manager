namespace SushiAirportManager.Core.Simulation;

public sealed class SeededRandom
{
    private const ulong Multiplier = 6364136223846793005UL;
    private const ulong Increment = 1442695040888963407UL;

    private ulong _state;

    public SeededRandom(ulong seed)
    {
        _state = 0;
        NextUInt32();
        _state += seed;
        NextUInt32();
    }

    public uint NextUInt32()
    {
        var previous = _state;
        _state = unchecked(previous * Multiplier + Increment);

        var xorShifted = (uint)(((previous >> 18) ^ previous) >> 27);
        var rotation = (int)(previous >> 59);

        return (xorShifted >> rotation) | (xorShifted << (-rotation & 31));
    }

    public int NextInt(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxExclusive, 0);
        return (int)(NextUInt32() % (uint)maxExclusive);
    }

    public double NextDouble() => NextUInt32() / (uint.MaxValue + 1.0);

    public double NextTriangular(double min, double mode, double max)
    {
        if (mode < min || mode > max)
        {
            throw new ArgumentOutOfRangeException(
                nameof(mode),
                mode,
                "The mode must lie between the minimum and the maximum.");
        }

        var span = max - min;

        if (span <= 0)
        {
            return min;
        }

        var draw = NextDouble();

        return draw < (mode - min) / span
            ? min + Math.Sqrt(draw * span * (mode - min))
            : max - Math.Sqrt((1 - draw) * span * (max - mode));
    }
}
