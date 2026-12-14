using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Tests;

public sealed class CashTextTests
{
    private static readonly FinanceRules _rules = FinanceRules.NewCeo;

    private static CashPosition Position(long balanceUnits, int deficitDays = 0, bool bankrupt = false) =>
        new(Money.FromUnits(balanceUnits), [], deficitDays, _rules.GraceDays, RescueAvailable: false, bankrupt);

    [Fact]
    public void A_positive_balance_has_no_deficit_warning() =>
        Assert.Equal(string.Empty, CashText.DeficitWarning(Position(1_000)));

    [Theory]
    [InlineData(0, "Below zero: 0 of 3 midnights in a row")]
    [InlineData(1, "Below zero: 1 of 3 midnights in a row")]
    [InlineData(2, "Below zero: 2 of 3 midnights in a row")]
    public void A_negative_balance_warns_with_how_far_through_the_grace_window_it_is(int deficitDays, string expected) =>
        Assert.Equal(expected, CashText.DeficitWarning(Position(-5, deficitDays)));

    [Fact]
    public void A_bankrupt_airport_shows_the_banner_and_not_the_warning()
    {
        Assert.Equal(string.Empty, CashText.DeficitWarning(Position(-5, 3, bankrupt: true)));
        Assert.Equal("BANKRUPT: the airport ran out of money.", CashText.BankruptBanner);
    }

    [Fact]
    public void An_offer_shows_what_it_pays_now_what_it_owes_and_how_long_it_runs()
    {
        var small = new LoanOffer(LoanTier.Small, Money.FromUnits(50_000), 300, 10);

        Assert.Equal("Small loan: $50,000 now, repay $51,500 over 10 days", CashText.OfferLabel(small));
    }

    [Fact]
    public void A_one_day_offer_says_day_and_the_rescue_says_emergency()
    {
        var oneDay = new LoanOffer(LoanTier.Medium, Money.FromUnits(1_000), 0, 1);

        Assert.Equal("Medium loan: $1,000 now, repay $1,000 over 1 day", CashText.OfferLabel(oneDay));
        Assert.StartsWith("Emergency loan: ", CashText.OfferLabel(_rules.Rescue), StringComparison.Ordinal);
    }

    [Fact]
    public void An_active_loan_shows_what_is_left_and_the_days_to_go()
    {
        var loan = new Loan(LoanTier.Large, Money.FromUnits(450_000), 22);

        Assert.Equal("Large loan: $450,000 left, 22 days to go", CashText.LoanLabel(loan));
        Assert.Equal("Large loan: $20,000 left, 1 day to go", CashText.LoanLabel(new Loan(LoanTier.Large, Money.FromUnits(20_000), 1)));
    }

    [Fact]
    public void Every_loan_issue_has_a_plain_sentence()
    {
        Assert.Equal("The Medium loan is already active.", LoanIssueText.Describe(new LoanAlreadyActive(LoanTier.Medium)));
        Assert.Equal("The rescue loan is only for an airport below zero, and only once.", LoanIssueText.Describe(new RescueNotAvailable()));
        Assert.Equal("The airport is bankrupt.", LoanIssueText.Describe(new AirportBankrupt()));
        Assert.Equal("The Large loan is not offered.", LoanIssueText.Describe(new LoanNotOffered(LoanTier.Large)));
    }

    [Fact]
    public void An_unknown_loan_issue_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanIssueText.Describe(new UnknownIssue()));

    private sealed record UnknownIssue : LoanIssue;
}
