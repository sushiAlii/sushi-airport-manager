using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Tests;

public sealed class MoneyTests
{
    [Fact]
    public void Zero_has_no_cents() =>
        Assert.Equal(0, Money.Zero.Cents);

    [Fact]
    public void Whole_units_are_stored_as_cents() =>
        Assert.Equal(1_250_00, Money.FromUnits(1_250).Cents);

    [Fact]
    public void Adding_sums_cents() =>
        Assert.Equal(Money.FromUnits(15), Money.FromUnits(10).Plus(Money.FromUnits(5)));

    [Fact]
    public void Multiplying_scales_cents() =>
        Assert.Equal(Money.FromUnits(36), Money.FromUnits(12).Times(3));

    [Fact]
    public void Money_orders_by_amount()
    {
        Assert.True(Money.FromUnits(5) < Money.FromUnits(6));
        Assert.True(Money.FromUnits(6) > Money.FromUnits(5));
        Assert.True(Money.FromUnits(5) <= Money.FromUnits(5));
        Assert.True(Money.FromUnits(5) >= Money.FromUnits(5));
    }

    [Fact]
    public void Overflowing_arithmetic_throws_instead_of_wrapping()
    {
        var huge = new Money(long.MaxValue);

        Assert.Throws<OverflowException>(() => Money.FromUnits(long.MaxValue / 50));
        Assert.Throws<OverflowException>(() => huge.Plus(Money.FromUnits(1)));
        Assert.Throws<OverflowException>(() => huge.Times(2));
        Assert.Throws<OverflowException>(() => Money.Sum([huge, Money.FromUnits(1)]));
    }

    [Fact]
    public void Summing_an_empty_list_gives_zero() =>
        Assert.Equal(Money.Zero, Money.Sum([]));

    [Fact]
    public void Summing_adds_every_amount() =>
        Assert.Equal(Money.FromUnits(60), Money.Sum([Money.FromUnits(10), Money.FromUnits(20), Money.FromUnits(30)]));
}
