using System.Globalization;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public static class MoneyText
{
    private const int CentsPerUnit = 100;

    public static string Format(Money money)
    {
        var units = decimal.Round(Math.Abs((decimal)money.Cents) / CentsPerUnit, MidpointRounding.AwayFromZero);
        var text = units.ToString("N0", CultureInfo.InvariantCulture);

        return money.Cents < 0 && units > 0 ? "-$" + text : "$" + text;
    }
}
