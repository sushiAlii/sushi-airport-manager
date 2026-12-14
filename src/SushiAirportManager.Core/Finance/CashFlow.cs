using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Finance;

public static class CashFlow
{
    public static CashFlowSummary Over(IReadOnlyList<Transaction> transactions, SimulationTime now, SimulationTime window)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        var start = now.Minus(window);
        var income = Money.Zero;
        var costs = Money.Zero;
        var loanPayments = Money.Zero;
        var construction = Money.Zero;

        for (var index = transactions.Count - 1; index >= 0; index--)
        {
            var transaction = transactions[index];

            if (transaction.At <= start)
            {
                break;
            }

            if (transaction.At > now)
            {
                continue;
            }

            switch (transaction.Kind)
            {
                case TransactionKind.LandingFee:
                case TransactionKind.PassengerFees:
                    income = income.Plus(transaction.Amount);
                    break;
                case TransactionKind.RunningCost:
                case TransactionKind.MovementCost:
                    costs = costs.Plus(transaction.Amount.Negated());
                    break;
                case TransactionKind.LoanInstalment:
                    loanPayments = loanPayments.Plus(transaction.Amount.Negated());
                    break;
                case TransactionKind.Construction:
                    construction = construction.Plus(transaction.Amount.Negated());
                    break;
                case TransactionKind.LoanReceived:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(transactions), transaction.Kind, "Unknown transaction kind.");
            }
        }

        return new CashFlowSummary(income, costs, loanPayments, construction);
    }
}
