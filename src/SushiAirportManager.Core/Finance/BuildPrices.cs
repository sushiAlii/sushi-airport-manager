using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public sealed record BuildPrices(Func<AircraftSizeClass, Money> GatePriceFor, Money Taxiway, Money Runway)
{
    public static BuildPrices Default { get; } = new(
        GatePriceFor: DefaultGatePrice,
        Taxiway: Money.FromUnits(40_000),
        Runway: Money.FromUnits(1_500_000));

    private static Money DefaultGatePrice(AircraftSizeClass size) =>
        Money.FromUnits(size switch
        {
            AircraftSizeClass.Light => 25_000,
            AircraftSizeClass.Medium => 120_000,
            AircraftSizeClass.Heavy => 300_000,
            AircraftSizeClass.Super => 600_000,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        });
}
