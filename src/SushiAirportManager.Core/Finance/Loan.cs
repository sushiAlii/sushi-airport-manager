using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public sealed record Loan(LoanTier Tier, Money Remaining, int DaysLeft)
{
    public Money NextInstalment => DaysLeft <= 1 ? Remaining : Remaining.DividedBy(DaysLeft);

    public bool IsRepaid => DaysLeft <= 0;

    public Loan AfterInstalment() => new(Tier, Remaining.Minus(NextInstalment), DaysLeft - 1);
}
