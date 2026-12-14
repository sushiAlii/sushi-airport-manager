using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class CashFlowTests
{
    private static readonly SimulationTime _day = SimulationTime.FromSeconds(24 * 3_600);

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static Transaction Credit(TransactionKind kind, double hour, long units) =>
        new(Hours(hour), kind, Money.FromUnits(units), new FlightId(1_001));

    private static Transaction Debit(TransactionKind kind, double hour, long units) =>
        new(Hours(hour), kind, Money.FromUnits(-units), null);

    [Fact]
    public void An_empty_log_has_no_cash_flow()
    {
        var summary = CashFlow.Over([], Hours(30), _day);

        Assert.Equal(Money.Zero, summary.Income);
        Assert.Equal(Money.Zero, summary.Costs);
        Assert.Equal(Money.Zero, summary.LoanPayments);
        Assert.Equal(Money.Zero, summary.Net);
    }

    [Fact]
    public void Fees_are_income_and_running_and_movement_costs_are_costs_both_as_positive_amounts()
    {
        Transaction[] log =
        [
            Credit(TransactionKind.LandingFee, 6, 800),
            Credit(TransactionKind.PassengerFees, 7, 1_728),
            Debit(TransactionKind.RunningCost, 7, 1_230),
            Debit(TransactionKind.MovementCost, 7, 190),
        ];

        var summary = CashFlow.Over(log, Hours(8), _day);

        Assert.Equal(Money.FromUnits(2_528), summary.Income);
        Assert.Equal(Money.FromUnits(1_420), summary.Costs);
        Assert.Equal(Money.Zero, summary.LoanPayments);
        Assert.Equal(Money.FromUnits(1_108), summary.Net);
    }

    [Fact]
    public void Loan_instalments_are_payments_and_loan_principal_is_not_income()
    {
        Transaction[] log =
        [
            Credit(TransactionKind.LoanReceived, 5, 50_000),
            Debit(TransactionKind.LoanInstalment, 6, 5_150),
            Credit(TransactionKind.LandingFee, 6, 800),
        ];

        var summary = CashFlow.Over(log, Hours(8), _day);

        Assert.Equal(Money.FromUnits(800), summary.Income);
        Assert.Equal(Money.FromUnits(5_150), summary.LoanPayments);
        Assert.Equal(Money.FromUnits(800 - 5_150), summary.Net);
    }

    [Fact]
    public void Only_the_window_counts_with_the_start_excluded_and_the_end_included()
    {
        Transaction[] log =
        [
            Credit(TransactionKind.LandingFee, 6, 100),
            Credit(TransactionKind.LandingFee, 6.1, 200),
            Credit(TransactionKind.LandingFee, 30, 400),
            Credit(TransactionKind.LandingFee, 30.1, 800),
        ];

        var summary = CashFlow.Over(log, Hours(30), _day);

        Assert.Equal(Money.FromUnits(600), summary.Income);
    }

    [Fact]
    public void A_shorter_window_only_sees_the_recent_log()
    {
        Transaction[] log =
        [
            Credit(TransactionKind.LandingFee, 6, 100),
            Credit(TransactionKind.LandingFee, 29, 200),
        ];

        var summary = CashFlow.Over(log, Hours(30), Hours(2));

        Assert.Equal(Money.FromUnits(200), summary.Income);
    }

    [Fact]
    public void Net_is_income_minus_costs_minus_loan_payments()
    {
        Transaction[] log =
        [
            Credit(TransactionKind.PassengerFees, 10, 9_000),
            Debit(TransactionKind.RunningCost, 11, 2_000),
            Debit(TransactionKind.MovementCost, 11, 500),
            Debit(TransactionKind.LoanInstalment, 12, 1_000),
        ];

        var summary = CashFlow.Over(log, Hours(13), _day);

        Assert.Equal(summary.Income.Minus(summary.Costs).Minus(summary.LoanPayments), summary.Net);
        Assert.Equal(Money.FromUnits(5_500), summary.Net);
    }

    [Fact]
    public void Every_transaction_kind_is_accounted_for_so_a_new_kind_cannot_slip_through()
    {
        var log = Enum.GetValues<TransactionKind>()
            .Select(kind => new Transaction(Hours(1), kind, TransactionKinds.IsCredit(kind) ? Money.FromUnits(10) : Money.FromUnits(-10), null))
            .ToList();

        var summary = CashFlow.Over(log, Hours(2), _day);

        Assert.Equal(Money.FromUnits(20), summary.Income);
        Assert.Equal(Money.FromUnits(20), summary.Costs);
        Assert.Equal(Money.FromUnits(10), summary.LoanPayments);
    }

    [Fact]
    public void A_treasury_log_sums_to_the_balance_change_apart_from_loan_principal()
    {
        var treasury = new Treasury(FinanceRules.NewCeo);
        treasury.Earn(TransactionKind.LandingFee, Money.FromUnits(800), Hours(6));
        treasury.Spend(TransactionKind.RunningCost, Money.FromUnits(1_230), Hours(7));
        treasury.TakeLoan(LoanTier.Small, Hours(8));
        treasury.SettleDay(_day);

        var summary = CashFlow.Over(treasury.Transactions, _day, _day);
        var principal = FinanceRules.NewCeo.OfferFor(LoanTier.Small).Principal;

        Assert.Equal(treasury.Balance.Minus(FinanceRules.NewCeo.StartingFunds).Minus(principal), summary.Net);
    }
}
