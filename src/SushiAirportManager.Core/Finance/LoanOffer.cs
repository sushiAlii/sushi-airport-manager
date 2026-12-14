using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public sealed record LoanOffer(LoanTier Tier, Money Principal, int InterestBasisPoints, int Days)
{
    public Money Principal { get; } = Principal.Cents > 0
        ? Principal
        : throw new ArgumentOutOfRangeException(nameof(Principal), Principal, "A loan must pay out something.");

    public int InterestBasisPoints { get; } = InterestBasisPoints >= 0
        ? InterestBasisPoints
        : throw new ArgumentOutOfRangeException(nameof(InterestBasisPoints), InterestBasisPoints, "Interest cannot be negative.");

    public int Days { get; } = Days >= 1
        ? Days
        : throw new ArgumentOutOfRangeException(nameof(Days), Days, "A loan lasts at least a day.");

    public Money TotalRepayment => Principal.Plus(Principal.Share(InterestBasisPoints));
}
