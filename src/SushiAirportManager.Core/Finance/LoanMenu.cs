namespace SushiAirportManager.Core.Finance;

public static class LoanMenu
{
    public static IReadOnlyList<LoanOption> For(CashPosition position, FinanceRules rules)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(rules);

        return [.. rules.Menu.Select(offer => Ordinary(offer, position)), Rescue(position, rules)];
    }

    private static LoanOption Ordinary(LoanOffer offer, CashPosition position) =>
        ActiveOf(position, offer.Tier) is { } active
            ? new LoanOption(offer.Tier, CashText.LoanLabel(active), CanTake: false, Visible: true)
            : new LoanOption(offer.Tier, CashText.OfferLabel(offer), CanTake: !position.IsBankrupt, Visible: true);

    private static LoanOption Rescue(CashPosition position, FinanceRules rules) =>
        ActiveOf(position, LoanTier.Emergency) is { } active
            ? new LoanOption(LoanTier.Emergency, CashText.LoanLabel(active), CanTake: false, Visible: true)
            : new LoanOption(
                LoanTier.Emergency,
                CashText.OfferLabel(rules.Rescue),
                CanTake: position.RescueAvailable,
                Visible: position.RescueAvailable);

    private static Loan? ActiveOf(CashPosition position, LoanTier tier) =>
        position.Loans.FirstOrDefault(loan => loan.Tier == tier);
}
