using System.Globalization;

namespace SushiAirportManager.Core.Finance;

public static class CashText
{
    public const string BankruptBanner = "BANKRUPT: the airport ran out of money.";

    public const int FlowLineCount = 5;

    public static string BalanceLine(CashPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);

        return $"Cash: {MoneyText.Format(position.Balance)}";
    }

    public static IReadOnlyList<string> FlowLines(CashFlowSummary summary) =>
    [
        $"Income: {MoneyText.Format(summary.Income)}",
        $"Costs: {MoneyText.Format(summary.Costs)}",
        $"Loan payments: {MoneyText.Format(summary.LoanPayments)}",
        $"Building: {MoneyText.Format(summary.Construction)}",
        $"Net: {MoneyText.Format(summary.Net)}",
    ];

    public static string DeficitWarning(CashPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);

        return position.IsBankrupt || position.Balance.Cents >= 0
            ? string.Empty
            : string.Create(
                CultureInfo.InvariantCulture,
                $"Below zero: {position.DeficitDays} of {position.GraceDays} midnights in a row");
    }

    public static string OfferLabel(LoanOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{offer.Tier} loan: {MoneyText.Format(offer.Principal)} now, repay {MoneyText.Format(offer.TotalRepayment)} over {Days(offer.Days)}");
    }

    public static string LoanLabel(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{loan.Tier} loan: {MoneyText.Format(loan.Remaining)} left, {Days(loan.DaysLeft)} to go");
    }

    private static string Days(int count) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? "day" : "days")}");
}
