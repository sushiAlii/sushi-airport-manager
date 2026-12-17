using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TreasuryTests
{
    private static readonly FinanceRules _rules = FinanceRules.NewCeo;

    private static SimulationTime Midnight(int day) => new SimulationDay(day).Start;

    private static SimulationTime Hour(int hour) => SimulationTime.FromSeconds(hour * 3_600);

    private static Treasury Broke()
    {
        var treasury = new Treasury(_rules);
        treasury.Spend(TransactionKind.RunningCost, _rules.StartingFunds.Plus(Money.FromUnits(1)), Hour(1));

        return treasury;
    }

    [Fact]
    public void A_new_treasury_holds_the_starting_funds_and_nothing_else()
    {
        var treasury = new Treasury(_rules);

        Assert.Equal(_rules.StartingFunds, treasury.Balance);
        Assert.Empty(treasury.Transactions);
        Assert.Empty(treasury.Loans);
        Assert.Equal(0, treasury.DeficitDays);
        Assert.False(treasury.RescueUsed);
        Assert.False(treasury.IsBankrupt);
    }

    [Fact]
    public void Earning_raises_the_balance_and_records_a_positive_transaction_for_the_flight()
    {
        var treasury = new Treasury(_rules);

        treasury.Earn(TransactionKind.LandingFee, Money.FromUnits(800), Hour(6), new FlightId(1_003));

        Assert.Equal(_rules.StartingFunds.Plus(Money.FromUnits(800)), treasury.Balance);
        Assert.Equal(
            new Transaction(Hour(6), TransactionKind.LandingFee, Money.FromUnits(800), new FlightId(1_003)),
            Assert.Single(treasury.Transactions));
    }

    [Fact]
    public void Spending_lowers_the_balance_and_records_a_negative_transaction()
    {
        var treasury = new Treasury(_rules);

        treasury.Spend(TransactionKind.RunningCost, Money.FromUnits(850), Hour(1));

        Assert.Equal(_rules.StartingFunds.Minus(Money.FromUnits(850)), treasury.Balance);
        Assert.Equal(
            new Transaction(Hour(1), TransactionKind.RunningCost, Money.FromUnits(-850), null),
            Assert.Single(treasury.Transactions));
    }

    [Theory]
    [InlineData(TransactionKind.RunningCost)]
    [InlineData(TransactionKind.MovementCost)]
    [InlineData(TransactionKind.LoanInstalment)]
    [InlineData(TransactionKind.Construction)]
    public void Earning_with_a_cost_kind_is_rejected(TransactionKind kind) =>
        Assert.Throws<ArgumentException>(() => new Treasury(_rules).Earn(kind, Money.FromUnits(1), Hour(1)));

    [Theory]
    [InlineData(TransactionKind.LandingFee)]
    [InlineData(TransactionKind.PassengerFees)]
    [InlineData(TransactionKind.LoanReceived)]
    public void Spending_with_an_income_kind_is_rejected(TransactionKind kind) =>
        Assert.Throws<ArgumentException>(() => new Treasury(_rules).Spend(kind, Money.FromUnits(1), Hour(1)));

    [Fact]
    public void An_amount_below_zero_is_rejected()
    {
        var treasury = new Treasury(_rules);

        Assert.Throws<ArgumentOutOfRangeException>(() => treasury.Earn(TransactionKind.LandingFee, Money.FromUnits(-1), Hour(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => treasury.Spend(TransactionKind.RunningCost, Money.FromUnits(-1), Hour(1)));
    }

    [Fact]
    public void The_balance_is_always_the_starting_funds_plus_every_transaction()
    {
        var treasury = new Treasury(_rules);

        for (var hour = 1; hour <= 48; hour++)
        {
            treasury.Spend(TransactionKind.RunningCost, Money.FromUnits(1_230), Hour(hour));
            treasury.Earn(TransactionKind.LandingFee, Money.FromUnits(800 + hour), Hour(hour));

            if (hour % 24 == 0)
            {
                treasury.SettleDay(Hour(hour));
            }

            if (hour == 5)
            {
                treasury.TakeLoan(LoanTier.Medium, Hour(hour));
            }
        }

        Assert.Equal(
            _rules.StartingFunds.Plus(Money.Sum(treasury.Transactions.Select(transaction => transaction.Amount))),
            treasury.Balance);
    }

    [Fact]
    public void Taking_a_loan_pays_the_principal_now_and_owes_the_principal_plus_flat_interest()
    {
        var treasury = new Treasury(_rules);
        var offer = _rules.OfferFor(LoanTier.Small);

        var result = treasury.TakeLoan(LoanTier.Small, Hour(2));

        Assert.True(result.IsSuccess);
        Assert.Equal(_rules.StartingFunds.Plus(offer.Principal), treasury.Balance);
        Assert.Equal(
            new Transaction(Hour(2), TransactionKind.LoanReceived, offer.Principal, null),
            treasury.Transactions[^1]);
        Assert.Equal(new Loan(LoanTier.Small, offer.TotalRepayment, offer.Days), Assert.Single(treasury.Loans));
        Assert.Equal(offer.Principal.Plus(offer.Principal.Share(offer.InterestBasisPoints)), offer.TotalRepayment);
    }

    [Fact]
    public void A_second_loan_of_the_same_tier_is_refused_until_the_first_is_repaid()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Medium, Hour(1));

        var second = treasury.TakeLoan(LoanTier.Medium, Hour(2));

        Assert.False(second.IsSuccess);
        Assert.Equal(new LoanAlreadyActive(LoanTier.Medium), second.Error);
        Assert.Single(treasury.Loans);
    }

    [Fact]
    public void Loans_of_different_tiers_can_run_at_the_same_time_in_tier_order()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Large, Hour(1));
        treasury.TakeLoan(LoanTier.Small, Hour(2));

        Assert.Equal([LoanTier.Small, LoanTier.Large], treasury.Loans.Select(loan => loan.Tier));
    }

    [Theory]
    [InlineData(LoanTier.Small)]
    [InlineData(LoanTier.Medium)]
    [InlineData(LoanTier.Large)]
    public void Settling_every_day_of_a_loan_repays_exactly_principal_plus_interest_and_removes_it(LoanTier tier)
    {
        var treasury = new Treasury(_rules);
        var offer = _rules.OfferFor(tier);
        treasury.TakeLoan(tier, Hour(1));

        for (var day = 1; day <= offer.Days; day++)
        {
            treasury.SettleDay(Midnight(day));
        }

        var repaid = Money.Sum(treasury.Transactions
            .Where(transaction => transaction.Kind == TransactionKind.LoanInstalment)
            .Select(transaction => transaction.Amount.Negated()));

        Assert.Equal(offer.TotalRepayment, repaid);
        Assert.Empty(treasury.Loans);
        Assert.Equal(offer.Days, treasury.Transactions.Count(transaction => transaction.Kind == TransactionKind.LoanInstalment));
    }

    [Fact]
    public void Instalments_that_do_not_divide_evenly_leave_no_rounding_drift()
    {
        var odd = new LoanOffer(LoanTier.Small, new Money(1_000_01), 0, 3);
        var rules = _rules with { Menu = [odd, .. _rules.Menu.Skip(1)] };
        var treasury = new Treasury(rules);
        treasury.TakeLoan(LoanTier.Small, Hour(1));

        for (var day = 1; day <= 3; day++)
        {
            treasury.SettleDay(Midnight(day));
        }

        var instalments = treasury.Transactions
            .Where(transaction => transaction.Kind == TransactionKind.LoanInstalment)
            .Select(transaction => transaction.Amount.Negated().Cents)
            .ToList();

        Assert.Equal([33_333, 33_334, 33_334], instalments);
        Assert.Empty(treasury.Loans);
    }

    [Fact]
    public void An_instalment_can_push_the_balance_below_zero_because_overdraft_is_allowed()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Large, Hour(1));
        treasury.Spend(TransactionKind.RunningCost, treasury.Balance.Minus(Money.FromUnits(10)), Hour(2));

        treasury.SettleDay(Midnight(1));

        Assert.True(treasury.Balance < Money.Zero);
        Assert.Equal(1, treasury.DeficitDays);
    }

    [Fact]
    public void Instalments_come_out_before_the_deficit_check_at_midnight()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Small, Hour(1));
        treasury.Spend(TransactionKind.RunningCost, treasury.Balance.Minus(Money.FromUnits(100)), Hour(2));

        treasury.SettleDay(Midnight(1));

        Assert.Equal(1, treasury.DeficitDays);
    }

    [Fact]
    public void A_positive_balance_at_midnight_keeps_the_deficit_counter_at_zero()
    {
        var treasury = new Treasury(_rules);

        treasury.SettleDay(Midnight(1));

        Assert.Equal(0, treasury.DeficitDays);
        Assert.False(treasury.IsBankrupt);
    }

    [Fact]
    public void Consecutive_negative_midnights_count_up_and_the_last_one_of_the_grace_window_bankrupts_the_airport()
    {
        var treasury = Broke();

        for (var day = 1; day < _rules.GraceDays; day++)
        {
            treasury.SettleDay(Midnight(day));
            Assert.Equal(day, treasury.DeficitDays);
            Assert.False(treasury.IsBankrupt);
        }

        treasury.SettleDay(Midnight(_rules.GraceDays));

        Assert.Equal(_rules.GraceDays, treasury.DeficitDays);
        Assert.True(treasury.IsBankrupt);
    }

    [Fact]
    public void A_positive_midnight_in_the_middle_of_a_slide_resets_the_counter()
    {
        var treasury = Broke();
        treasury.SettleDay(Midnight(1));
        treasury.SettleDay(Midnight(2));
        treasury.Earn(TransactionKind.PassengerFees, _rules.StartingFunds, Hour(60));

        treasury.SettleDay(Midnight(3));
        treasury.Spend(TransactionKind.RunningCost, _rules.StartingFunds.Plus(_rules.StartingFunds), Hour(80));
        treasury.SettleDay(Midnight(4));

        Assert.Equal(1, treasury.DeficitDays);
        Assert.False(treasury.IsBankrupt);
    }

    [Fact]
    public void The_rescue_loan_is_refused_while_the_balance_is_not_below_zero()
    {
        var treasury = new Treasury(_rules);

        var result = treasury.TakeLoan(LoanTier.Emergency, Hour(1));

        Assert.False(result.IsSuccess);
        Assert.Equal(new RescueNotAvailable(), result.Error);
        Assert.False(treasury.RescueUsed);
    }

    [Fact]
    public void The_rescue_loan_pays_out_resets_the_deficit_counter_and_is_used_up()
    {
        var treasury = Broke();
        treasury.SettleDay(Midnight(1));
        treasury.SettleDay(Midnight(2));

        var result = treasury.TakeLoan(LoanTier.Emergency, Hour(60));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, treasury.DeficitDays);
        Assert.True(treasury.RescueUsed);
        Assert.Contains(treasury.Loans, loan => loan.Tier == LoanTier.Emergency);
    }

    [Fact]
    public void The_rescue_loan_can_only_be_taken_once_even_when_the_airport_is_broke_again()
    {
        var treasury = Broke();
        treasury.TakeLoan(LoanTier.Emergency, Hour(2));
        treasury.Spend(TransactionKind.RunningCost, treasury.Balance.Plus(Money.FromUnits(1)), Hour(3));

        var again = treasury.TakeLoan(LoanTier.Emergency, Hour(4));

        Assert.Equal(new RescueNotAvailable(), again.Error);
    }

    [Fact]
    public void A_bankrupt_airport_cannot_take_any_loan()
    {
        var treasury = Broke();

        for (var day = 1; day <= _rules.GraceDays; day++)
        {
            treasury.SettleDay(Midnight(day));
        }

        Assert.Equal(new AirportBankrupt(), treasury.TakeLoan(LoanTier.Small, Hour(100)).Error);
        Assert.Equal(new AirportBankrupt(), treasury.TakeLoan(LoanTier.Emergency, Hour(100)).Error);
    }

    [Fact]
    public void Settling_after_bankruptcy_changes_nothing()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Large, Hour(1));
        treasury.Spend(TransactionKind.RunningCost, treasury.Balance.Plus(Money.FromUnits(1)), Hour(2));

        for (var day = 1; day <= _rules.GraceDays; day++)
        {
            treasury.SettleDay(Midnight(day));
        }

        var balance = treasury.Balance;
        var transactions = treasury.Transactions.Count;
        var loans = treasury.Loans.ToList();
        var deficit = treasury.DeficitDays;

        treasury.SettleDay(Midnight(_rules.GraceDays + 1));

        Assert.True(treasury.IsBankrupt);
        Assert.Equal(balance, treasury.Balance);
        Assert.Equal(transactions, treasury.Transactions.Count);
        Assert.Equal(loans, treasury.Loans);
        Assert.Equal(deficit, treasury.DeficitDays);
    }

    [Fact]
    public void A_treasury_refuses_a_grace_window_shorter_than_a_day()
    {
        Assert.Throws<ArgumentException>(() => new Treasury(_rules with { GraceDays = 0 }));
        Assert.Throws<ArgumentException>(() => new Treasury(_rules with { GraceDays = -1 }));
    }

    [Fact]
    public void A_treasury_refuses_a_menu_with_a_repeated_tier()
    {
        var repeated = _rules with { Menu = [_rules.Menu[0], _rules.Menu[0]] };

        Assert.Throws<ArgumentException>(() => new Treasury(repeated));
    }

    [Fact]
    public void A_treasury_refuses_an_emergency_offer_on_the_menu()
    {
        var withRescueOnTheMenu = _rules with { Menu = [.. _rules.Menu, _rules.Rescue] };

        Assert.Throws<ArgumentException>(() => new Treasury(withRescueOnTheMenu));
    }

    [Fact]
    public void A_treasury_refuses_a_rescue_that_is_not_an_emergency_offer()
    {
        var notARescue = _rules with { Rescue = _rules.Menu[0] };

        Assert.Throws<ArgumentException>(() => new Treasury(notARescue));
    }

    [Fact]
    public void A_menu_that_leaves_out_a_tier_is_fine_and_refuses_that_tier_without_throwing()
    {
        var treasury = new Treasury(_rules with { Menu = [_rules.Menu[0]] });

        Assert.True(treasury.TakeLoan(LoanTier.Small, Hour(1)).IsSuccess);
        Assert.Equal(new LoanNotOffered(LoanTier.Medium), treasury.CanTake(LoanTier.Medium));

        var refused = treasury.TakeLoan(LoanTier.Medium, Hour(1));

        Assert.False(refused.IsSuccess);
        Assert.Equal(new LoanNotOffered(LoanTier.Medium), refused.Error);
        Assert.Single(treasury.Loans);
    }

    [Fact]
    public void The_rules_say_which_tiers_they_offer()
    {
        var onlySmall = _rules with { Menu = [_rules.Menu[0]] };

        Assert.True(onlySmall.Offers(LoanTier.Small));
        Assert.False(onlySmall.Offers(LoanTier.Medium));
        Assert.False(onlySmall.Offers(LoanTier.Large));
        Assert.True(onlySmall.Offers(LoanTier.Emergency));
    }

    [Fact]
    public void Checking_a_loan_changes_nothing_and_matches_what_taking_it_would_say()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Small, Hour(1));
        var before = (treasury.Balance, treasury.Transactions.Count, treasury.Loans.Count);

        Assert.Equal(new LoanAlreadyActive(LoanTier.Small), treasury.CanTake(LoanTier.Small));
        Assert.Null(treasury.CanTake(LoanTier.Medium));
        Assert.Equal(new RescueNotAvailable(), treasury.CanTake(LoanTier.Emergency));
        Assert.Equal(before, (treasury.Balance, treasury.Transactions.Count, treasury.Loans.Count));
    }

    [Fact]
    public void Checking_the_rescue_passes_only_while_below_zero_and_unused()
    {
        var treasury = Broke();

        Assert.Null(treasury.CanTake(LoanTier.Emergency));

        treasury.TakeLoan(LoanTier.Emergency, Hour(2));
        treasury.Spend(TransactionKind.RunningCost, treasury.Balance.Plus(Money.FromUnits(1)), Hour(3));

        Assert.Equal(new RescueNotAvailable(), treasury.CanTake(LoanTier.Emergency));
    }

    [Fact]
    public void Nothing_can_be_taken_once_bankrupt()
    {
        var treasury = Broke();

        for (var day = 1; day <= _rules.GraceDays; day++)
        {
            treasury.SettleDay(Midnight(day));
        }

        Assert.Equal(new AirportBankrupt(), treasury.CanTake(LoanTier.Small));
        Assert.Equal(new AirportBankrupt(), treasury.CanTake(LoanTier.Emergency));
    }

    [Fact]
    public void The_position_reports_balance_loans_deficit_grace_rescue_and_bankruptcy()
    {
        var treasury = new Treasury(_rules);

        var fresh = treasury.Position();

        Assert.Equal(_rules.StartingFunds, fresh.Balance);
        Assert.Empty(fresh.Loans);
        Assert.Equal(0, fresh.DeficitDays);
        Assert.Equal(_rules.GraceDays, fresh.GraceDays);
        Assert.False(fresh.RescueAvailable);
        Assert.False(fresh.IsBankrupt);
    }

    [Fact]
    public void The_position_offers_the_rescue_while_below_zero_and_not_after_bankruptcy()
    {
        var treasury = Broke();
        treasury.SettleDay(Midnight(1));

        var slipping = treasury.Position();

        Assert.True(slipping.RescueAvailable);
        Assert.Equal(1, slipping.DeficitDays);

        treasury.SettleDay(Midnight(2));
        treasury.SettleDay(Midnight(3));

        var bankrupt = treasury.Position();

        Assert.True(bankrupt.IsBankrupt);
        Assert.False(bankrupt.RescueAvailable);
    }

    [Fact]
    public void The_position_lists_the_active_loans_in_tier_order_as_a_snapshot()
    {
        var treasury = new Treasury(_rules);
        treasury.TakeLoan(LoanTier.Large, Hour(1));
        treasury.TakeLoan(LoanTier.Small, Hour(1));

        var position = treasury.Position();
        treasury.SettleDay(Midnight(1));

        Assert.Equal([LoanTier.Small, LoanTier.Large], position.Loans.Select(loan => loan.Tier));
        Assert.Equal(_rules.OfferFor(LoanTier.Small).TotalRepayment, position.Loans[0].Remaining);
    }

    [Fact]
    public void A_repaid_loan_has_nothing_left_to_pay()
    {
        var lastDay = new Loan(LoanTier.Small, Money.FromUnits(500), 1);

        var repaid = lastDay.AfterInstalment();

        Assert.Equal(Money.FromUnits(500), lastDay.NextInstalment);
        Assert.True(repaid.IsRepaid);
        Assert.Equal(Money.Zero, repaid.Remaining);
        Assert.Equal(Money.Zero, repaid.NextInstalment);
    }

    [Fact]
    public void Two_treasuries_given_the_same_operations_end_in_the_same_state()
    {
        var first = Scripted();
        var second = Scripted();

        Assert.Equal(first.Balance, second.Balance);
        Assert.Equal(first.Transactions, second.Transactions);
        Assert.Equal(first.Loans, second.Loans);
        Assert.Equal(first.DeficitDays, second.DeficitDays);
    }

    private static Treasury Scripted()
    {
        var treasury = new Treasury(_rules);

        treasury.TakeLoan(LoanTier.Large, Hour(1));
        treasury.TakeLoan(LoanTier.Small, Hour(1));

        for (var day = 1; day <= 12; day++)
        {
            treasury.Spend(TransactionKind.RunningCost, Money.FromUnits(31_000 + (day * 17)), Hour(day * 24));
            treasury.Earn(TransactionKind.PassengerFees, Money.FromUnits(29_000 + (day * 11)), Hour(day * 24));
            treasury.SettleDay(Midnight(day));
        }

        return treasury;
    }
}
