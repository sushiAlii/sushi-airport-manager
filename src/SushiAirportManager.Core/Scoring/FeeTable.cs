using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Scoring;

public sealed record FeeTable(
    Func<AircraftSizeClass, Money> LandingFeeFor,
    Func<AircraftSizeClass, int> SeatsFor,
    double LoadFactor,
    Money PassengerFee)
{
    public static FeeTable Default { get; } = new(
        LandingFeeFor: DefaultLandingFee,
        SeatsFor: DefaultSeats,
        LoadFactor: 0.8,
        PassengerFee: Money.FromUnits(12));

    public int PassengersFor(AircraftSizeClass size) =>
        (int)Math.Round(SeatsFor(size) * LoadFactor, MidpointRounding.AwayFromZero);

    public Money PassengerRevenueFor(AircraftSizeClass size) => PassengerFee.Times(PassengersFor(size));

    private static Money DefaultLandingFee(AircraftSizeClass size) =>
        Money.FromUnits(size switch
        {
            AircraftSizeClass.Light => 200,
            AircraftSizeClass.Medium => 800,
            AircraftSizeClass.Heavy => 2_500,
            AircraftSizeClass.Super => 5_000,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        });

    private static int DefaultSeats(AircraftSizeClass size) =>
        size switch
        {
            AircraftSizeClass.Light => 20,
            AircraftSizeClass.Medium => 180,
            AircraftSizeClass.Heavy => 300,
            AircraftSizeClass.Super => 500,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        };
}
