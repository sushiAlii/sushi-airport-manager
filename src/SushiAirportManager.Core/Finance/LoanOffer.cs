using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public sealed record LoanOffer(LoanTier Tier, Money Principal, int InterestBasisPoints, int Days)
{
    public Money TotalRepayment => Principal.Plus(Principal.Share(InterestBasisPoints));
}
