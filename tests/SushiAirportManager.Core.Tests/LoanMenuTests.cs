using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class LoanMenuTests
{
    private static readonly FinanceRules _rules = FinanceRules.NewCeo;

    private static CashPosition Position(
        IReadOnlyList<Loan>? loans = null,
        long balanceUnits = 1_000_000,
        bool rescueAvailable = false,
        bool bankrupt = false) =>
        new(Money.FromUnits(balanceUnits), loans ?? [], 0, _rules.GraceDays, rescueAvailable, bankrupt);

    private static LoanOption Of(IReadOnlyList<LoanOption> menu, LoanTier tier) => menu.Single(option => option.Tier == tier);

    [Fact]
    public void A_fresh_airport_offers_the_three_ordinary_loans_and_hides_the_rescue()
    {
        var menu = LoanMenu.For(Position(), _rules);

        Assert.Equal([LoanTier.Small, LoanTier.Medium, LoanTier.Large, LoanTier.Emergency], menu.Select(option => option.Tier));

        foreach (var offer in _rules.Menu)
        {
            var option = Of(menu, offer.Tier);

            Assert.Equal(CashText.OfferLabel(offer), option.Label);
            Assert.True(option.Visible);
            Assert.True(option.CanTake);
        }

        var rescue = Of(menu, LoanTier.Emergency);

        Assert.False(rescue.Visible);
        Assert.False(rescue.CanTake);
    }

    [Fact]
    public void An_active_loan_shows_what_is_left_and_cannot_be_taken_again_while_other_tiers_stay_open()
    {
        var active = new Loan(LoanTier.Small, Money.FromUnits(48_000), 8);

        var menu = LoanMenu.For(Position([active]), _rules);

        var small = Of(menu, LoanTier.Small);

        Assert.Equal(CashText.LoanLabel(active), small.Label);
        Assert.True(small.Visible);
        Assert.False(small.CanTake);
        Assert.True(Of(menu, LoanTier.Medium).CanTake);
        Assert.True(Of(menu, LoanTier.Large).CanTake);
    }

    [Fact]
    public void The_rescue_appears_when_it_is_available_and_can_be_taken()
    {
        var menu = LoanMenu.For(Position(balanceUnits: -5_000, rescueAvailable: true), _rules);

        var rescue = Of(menu, LoanTier.Emergency);

        Assert.Equal(CashText.OfferLabel(_rules.Rescue), rescue.Label);
        Assert.True(rescue.Visible);
        Assert.True(rescue.CanTake);
    }

    [Fact]
    public void An_active_rescue_loan_stays_on_screen_but_cannot_be_taken_again()
    {
        var active = new Loan(LoanTier.Emergency, Money.FromUnits(180_000), 12);

        var rescue = Of(LoanMenu.For(Position([active]), _rules), LoanTier.Emergency);

        Assert.Equal(CashText.LoanLabel(active), rescue.Label);
        Assert.True(rescue.Visible);
        Assert.False(rescue.CanTake);
    }

    [Fact]
    public void A_bankrupt_airport_can_take_nothing_but_still_shows_the_ordinary_offers()
    {
        var menu = LoanMenu.For(Position(balanceUnits: -90_000, bankrupt: true), _rules);

        Assert.All(menu, option => Assert.False(option.CanTake));
        Assert.All(menu.Where(option => option.Tier != LoanTier.Emergency), option => Assert.True(option.Visible));
        Assert.False(Of(menu, LoanTier.Emergency).Visible);
    }

    [Fact]
    public void A_menu_that_leaves_out_a_tier_leaves_it_off_the_screen()
    {
        var onlySmall = _rules with { Menu = [_rules.Menu[0]] };

        var menu = LoanMenu.For(Position(), onlySmall);

        Assert.Equal([LoanTier.Small, LoanTier.Emergency], menu.Select(option => option.Tier));
    }

    [Fact]
    public void The_menu_follows_a_real_treasury_through_a_loan_and_the_rescue()
    {
        var treasury = new Treasury(_rules with { StartingFunds = Money.FromUnits(1_000) });
        var noon = SimulationTime.FromSeconds(12 * 3_600);

        treasury.TakeLoan(LoanTier.Medium, noon);
        treasury.Spend(TransactionKind.RunningCost, treasury.Balance.Plus(Money.FromUnits(1)), noon);

        var below = LoanMenu.For(treasury.Position(), _rules);

        Assert.StartsWith("Medium loan: ", Of(below, LoanTier.Medium).Label, StringComparison.Ordinal);
        Assert.False(Of(below, LoanTier.Medium).CanTake);
        Assert.True(Of(below, LoanTier.Emergency).CanTake);

        treasury.TakeLoan(LoanTier.Emergency, noon);

        var rescued = LoanMenu.For(treasury.Position(), _rules);

        Assert.True(Of(rescued, LoanTier.Emergency).Visible);
        Assert.False(Of(rescued, LoanTier.Emergency).CanTake);
    }
}
