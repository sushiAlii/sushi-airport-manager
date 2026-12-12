using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Tests;

public sealed class SeededRandomTests
{
    private static int[] Draw(ulong seed, int count)
    {
        var random = new SeededRandom(seed);
        return [.. Enumerable.Range(0, count).Select(_ => random.NextInt(1000))];
    }

    [Fact]
    public void The_same_seed_produces_the_same_sequence() =>
        Assert.Equal(Draw(42, 50), Draw(42, 50));

    [Fact]
    public void Different_seeds_produce_different_sequences() =>
        Assert.NotEqual(Draw(1, 50), Draw(2, 50));

    [Fact]
    public void Doubles_stay_within_zero_and_one()
    {
        var random = new SeededRandom(7);

        var all = Enumerable.Range(0, 1000).Select(_ => random.NextDouble());

        Assert.All(all, value => Assert.InRange(value, 0.0, 1.0 - double.Epsilon));
    }
}
