using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public sealed record RunningCosts(
    Money RunwayPerHour,
    Money TaxiwayPerHour,
    Func<AircraftSizeClass, Money> GatePerHourFor,
    Func<AircraftSizeClass, Money> PerMovementFor)
{
    public static RunningCosts Default { get; } = new(
        RunwayPerHour: Money.FromUnits(350),
        TaxiwayPerHour: Money.FromUnits(45),
        GatePerHourFor: DefaultGateCost,
        PerMovementFor: DefaultMovementCost);

    public Money HourlyFor(Airfield airfield)
    {
        ArgumentNullException.ThrowIfNull(airfield);

        return RunwayPerHour.Times(airfield.Runways.Count)
            .Plus(TaxiwayPerHour.Times(airfield.Taxiways.Count))
            .Plus(Money.Sum(airfield.Gates.Select(gate => GatePerHourFor(gate.MaxSize))));
    }

    private static Money DefaultGateCost(AircraftSizeClass size) =>
        Money.FromUnits(size switch
        {
            AircraftSizeClass.Light => 10,
            AircraftSizeClass.Medium => 100,
            AircraftSizeClass.Heavy => 160,
            AircraftSizeClass.Super => 250,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        });

    private static Money DefaultMovementCost(AircraftSizeClass size) =>
        Money.FromUnits(size switch
        {
            AircraftSizeClass.Light => 30,
            AircraftSizeClass.Medium => 190,
            AircraftSizeClass.Heavy => 400,
            AircraftSizeClass.Super => 735,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        });
}
