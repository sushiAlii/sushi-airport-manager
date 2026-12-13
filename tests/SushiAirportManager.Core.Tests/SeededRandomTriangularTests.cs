using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Tests;

public sealed class SeededRandomTriangularTests
{
    private static IEnumerable<double> Draws(SeededRandom random, int count, double min, double mode, double max) =>
        Enumerable.Range(0, count).Select(_ => random.NextTriangular(min, mode, max));

    [Fact]
    public void Draws_stay_within_the_range()
    {
        var draws = Draws(new SeededRandom(1), 5_000, min: 0.9, mode: 1.0, max: 1.6);

        Assert.All(draws, draw => Assert.InRange(draw, 0.9, 1.6));
    }

    [Fact]
    public void The_mean_is_the_average_of_the_three_parameters()
    {
        var mean = Draws(new SeededRandom(2), 20_000, min: 0.9, mode: 1.0, max: 1.6).Average();

        Assert.InRange(mean, (0.9 + 1.0 + 1.6) / 3 - 0.01, (0.9 + 1.0 + 1.6) / 3 + 0.01);
    }

    [Fact]
    public void A_mode_at_the_minimum_never_falls_below_it()
    {
        var draws = Draws(new SeededRandom(3), 5_000, min: 0, mode: 0, max: 60);

        Assert.All(draws, draw => Assert.InRange(draw, 0, 60));
    }

    [Fact]
    public void An_empty_range_returns_its_only_value()
    {
        var draw = new SeededRandom(4).NextTriangular(5, 5, 5);

        Assert.Equal(5, draw);
    }

    [Fact]
    public void The_same_seed_gives_the_same_sequence()
    {
        var first = Draws(new SeededRandom(9), 50, min: 0, mode: 5, max: 60).ToList();
        var second = Draws(new SeededRandom(9), 50, min: 0, mode: 5, max: 60).ToList();

        Assert.Equal(first, second);
    }

    [Theory]
    [InlineData(10, 5, 20)]
    [InlineData(0, 30, 20)]
    [InlineData(20, 20, 10)]
    public void Parameters_that_are_not_ordered_are_rejected(double min, double mode, double max) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(1).NextTriangular(min, mode, max));
}
