using System.Runtime.InteropServices;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

[StructLayout(LayoutKind.Auto)]
public readonly record struct CashFlowSummary(Money Income, Money Costs, Money LoanPayments, Money Construction = default)
{
    public Money Net => Income.Minus(Costs).Minus(LoanPayments).Minus(Construction);
}
