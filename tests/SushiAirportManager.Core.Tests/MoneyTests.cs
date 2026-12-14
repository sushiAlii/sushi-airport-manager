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

    [Fact]
    public void Subtracting_takes_cents_away_and_can_go_below_zero()
    {
        Assert.Equal(Money.FromUnits(4), Money.FromUnits(10).Minus(Money.FromUnits(6)));
        Assert.Equal(Money.FromUnits(-5), Money.FromUnits(5).Minus(Money.FromUnits(10)));
    }

    [Fact]
    public void Negating_flips_the_sign() =>
        Assert.Equal(new Money(-1_250), new Money(1_250).Negated());

    [Fact]
    public void Dividing_drops_the_remainder_toward_zero()
    {
        Assert.Equal(new Money(3), new Money(10).DividedBy(3));
        Assert.Equal(new Money(5), new Money(10).DividedBy(2));
        Assert.Equal(new Money(-3), new Money(-10).DividedBy(3));
    }

    [Fact]
    public void Dividing_by_a_part_count_below_one_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.FromUnits(10).DividedBy(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.FromUnits(10).DividedBy(-1));
    }

    [Theory]
    [InlineData(10_000, 300, 300)]
    [InlineData(5_000_000, 800, 400_000)]
    [InlineData(1_001, 1_000, 100)]
    [InlineData(10_000, 0, 0)]
    public void A_share_takes_basis_points_of_the_amount_dropping_the_remainder(long cents, int basisPoints, long expected) =>
        Assert.Equal(new Money(expected), new Money(cents).Share(basisPoints));

    [Fact]
    public void Negating_or_subtracting_at_the_limits_throws_instead_of_wrapping()
    {
        Assert.Throws<OverflowException>(() => new Money(long.MinValue).Negated());
        Assert.Throws<OverflowException>(() => new Money(long.MinValue).Minus(Money.FromUnits(1)));
        Assert.Throws<OverflowException>(() => new Money(long.MaxValue).Share(10_000_000));
    }
}
