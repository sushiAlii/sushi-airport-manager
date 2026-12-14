using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Tests;

public sealed class MoneyTextTests
{
    [Theory]
    [InlineData(0, "$0")]
    [InlineData(4_402_800, "$44,028")]
    [InlineData(100, "$1")]
    [InlineData(100_000_000, "$1,000,000")]
    [InlineData(-120_000, "-$1,200")]
    [InlineData(-100, "-$1")]
    public void Whole_units_get_a_dollar_sign_and_thousands_separators(long cents, string expected) =>
        Assert.Equal(expected, MoneyText.Format(new Money(cents)));

    [Fact]
    public void The_largest_and_smallest_amounts_format_without_overflowing()
    {
        Assert.Equal("$92,233,720,368,547,758", MoneyText.Format(new Money(long.MaxValue)));
        Assert.Equal("-$92,233,720,368,547,758", MoneyText.Format(new Money(long.MinValue)));
    }

    [Theory]
    [InlineData(149, "$1")]
    [InlineData(150, "$2")]
    [InlineData(-149, "-$1")]
    [InlineData(-150, "-$2")]
    [InlineData(49, "$0")]
    [InlineData(-49, "$0")]
    public void Cents_round_to_the_nearest_unit_and_never_show_a_negative_zero(long cents, string expected) =>
        Assert.Equal(expected, MoneyText.Format(new Money(cents)));
}
