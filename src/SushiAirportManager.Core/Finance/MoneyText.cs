using System.Globalization;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public static class MoneyText
{
    private const int CentsPerUnit = 100;
    private const int HalfUnit = 50;

    public static string Format(Money money)
    {
        var units = (Math.Abs(money.Cents) + HalfUnit) / CentsPerUnit;
        var text = units.ToString("N0", CultureInfo.InvariantCulture);

        return money.Cents < 0 && units > 0 ? "-$" + text : "$" + text;
    }
}
