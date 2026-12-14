using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ConstructionCashTests
{
    private static readonly SimulationTime _day = SimulationTime.FromSeconds(24 * 3_600);

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static Transaction Spent(TransactionKind kind, double hour, long units) =>
        new(Hours(hour), kind, Money.FromUnits(-units), null);

    [Fact]
    public void Construction_is_a_cost_kind_so_it_cannot_be_earned()
    {
        Assert.False(TransactionKinds.IsCredit(TransactionKind.Construction));
        Assert.Throws<ArgumentException>(() => new Treasury(FinanceRules.NewCeo).Earn(TransactionKind.Construction, Money.FromUnits(1), Hours(1)));
    }

    [Fact]
    public void The_treasury_books_construction_as_a_debit()
    {
        var treasury = new Treasury(FinanceRules.NewCeo);

        treasury.Spend(TransactionKind.Construction, Money.FromUnits(120_000), Hours(2));

        Assert.Equal(FinanceRules.NewCeo.StartingFunds.Minus(Money.FromUnits(120_000)), treasury.Balance);
        Assert.Equal(
            new Transaction(Hours(2), TransactionKind.Construction, Money.FromUnits(-120_000), null),
            Assert.Single(treasury.Transactions));
    }

    [Fact]
    public void Construction_is_its_own_cash_flow_line_and_not_a_running_cost()
    {
        Transaction[] log =
        [
            Spent(TransactionKind.RunningCost, 7, 1_230),
            Spent(TransactionKind.Construction, 8, 300_000),
        ];

        var summary = CashFlow.Over(log, Hours(9), _day);

        Assert.Equal(Money.FromUnits(1_230), summary.Costs);
        Assert.Equal(Money.FromUnits(300_000), summary.Construction);
    }

    [Fact]
    public void The_net_includes_construction()
    {
        Transaction[] log =
        [
            new(Hours(6), TransactionKind.LandingFee, Money.FromUnits(800), null),
            Spent(TransactionKind.RunningCost, 7, 200),
            Spent(TransactionKind.Construction, 8, 500),
        ];

        Assert.Equal(Money.FromUnits(100), CashFlow.Over(log, Hours(9), _day).Net);
    }

    [Fact]
    public void Construction_outside_the_window_is_ignored()
    {
        Transaction[] log = [Spent(TransactionKind.Construction, 1, 300_000)];

        Assert.Equal(Money.Zero, CashFlow.Over(log, Hours(40), _day).Construction);
    }

    [Fact]
    public void A_summary_built_without_construction_has_none()
    {
        var summary = new CashFlowSummary(Money.FromUnits(10), Money.FromUnits(4), Money.FromUnits(1));

        Assert.Equal(Money.Zero, summary.Construction);
        Assert.Equal(Money.FromUnits(5), summary.Net);
    }

    [Fact]
    public void The_flow_text_has_a_building_line_between_loan_payments_and_net()
    {
        var summary = new CashFlowSummary(Money.FromUnits(12_000), Money.FromUnits(9_500), Money.FromUnits(1_000), Money.FromUnits(2_000));

        Assert.Equal(
            ["Income: $12,000", "Costs: $9,500", "Loan payments: $1,000", "Building: $2,000", "Net: -$500"],
            CashText.FlowLines(summary));
    }
}
