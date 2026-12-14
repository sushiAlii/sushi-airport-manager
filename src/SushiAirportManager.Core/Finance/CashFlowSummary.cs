using System.Runtime.InteropServices;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

[StructLayout(LayoutKind.Auto)]
public readonly record struct CashFlowSummary(Money Income, Money Costs, Money LoanPayments)
{
    public Money Net => Income.Minus(Costs).Minus(LoanPayments);
}
