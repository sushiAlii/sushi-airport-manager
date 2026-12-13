using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FeeTableTests
{
    private static readonly AircraftSizeClass[] _sizesSmallToLarge =
    [
        AircraftSizeClass.Light,
        AircraftSizeClass.Medium,
        AircraftSizeClass.Heavy,
        AircraftSizeClass.Super,
    ];

    [Fact]
    public void Landing_fees_grow_with_aircraft_size() =>
        Assert.Equal(
            _sizesSmallToLarge,
            _sizesSmallToLarge.OrderBy(FeeTable.Default.LandingFeeFor).ToArray());

    [Fact]
    public void Landing_fees_are_strictly_larger_for_each_step_up()
    {
        var fees = _sizesSmallToLarge.Select(FeeTable.Default.LandingFeeFor).ToList();

        Assert.Equal(fees.Count, fees.Distinct().Count());
    }

    [Fact]
    public void Passenger_counts_grow_with_aircraft_size()
    {
        var passengers = _sizesSmallToLarge.Select(FeeTable.Default.PassengersFor).ToList();

        Assert.Equal(passengers.Order().ToList(), passengers);
        Assert.Equal(passengers.Count, passengers.Distinct().Count());
    }

    [Fact]
    public void Passengers_are_seats_times_load_factor_rounded()
    {
        var fees = new FeeTable(
            LandingFeeFor: _ => Money.Zero,
            SeatsFor: _ => 181,
            LoadFactor: 0.8,
            PassengerFee: Money.FromUnits(1));

        Assert.Equal(145, fees.PassengersFor(AircraftSizeClass.Medium));
    }

    [Fact]
    public void Passenger_revenue_is_passengers_times_the_passenger_fee()
    {
        var fees = new FeeTable(
            LandingFeeFor: _ => Money.Zero,
            SeatsFor: _ => 100,
            LoadFactor: 0.5,
            PassengerFee: Money.FromUnits(12));

        Assert.Equal(Money.FromUnits(600), fees.PassengerRevenueFor(AircraftSizeClass.Medium));
    }

    [Fact]
    public void The_default_on_time_threshold_is_fifteen_minutes() =>
        Assert.Equal(SimulationTime.FromSeconds(15 * 60), ScoringRules.Default.OnTimeThreshold);

    [Fact]
    public void An_undefined_size_has_no_fee() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => FeeTable.Default.LandingFeeFor((AircraftSizeClass)99));
}
