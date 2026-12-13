using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Operations;

public sealed record TriangularRange(double Min, double Mode, double Max)
{
    public static TriangularRange Fixed(double value) => new(value, value, value);

    public double DrawFrom(SeededRandom random) => random.NextTriangular(Min, Mode, Max);
}
