using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Reputation;

namespace SushiAirportManager.Core.Finance;

public sealed record FinanceRules(
    Money StartingFunds,
    RunningCosts Costs,
    BuildPrices Prices,
    IReadOnlyList<LoanOffer> Menu,
    LoanOffer Rescue,
    int GraceDays,
    ReputationRules Reputation)
{
    private static readonly IReadOnlyList<LoanOffer> _menu =
    [
        new LoanOffer(LoanTier.Small, Money.FromUnits(50_000), 300, 10),
        new LoanOffer(LoanTier.Medium, Money.FromUnits(200_000), 800, 20),
        new LoanOffer(LoanTier.Large, Money.FromUnits(600_000), 1_500, 30),
    ];

    private static readonly LoanOffer _rescue = new(LoanTier.Emergency, Money.FromUnits(150_000), 2_500, 15);

    public static FinanceRules DecliningAirportHeir { get; } = Starting(Money.FromUnits(350_000), startingReputation: 3_500);

    public static FinanceRules NewCeo { get; } = Starting(Money.FromUnits(1_000_000), startingReputation: 5_000);

    public static FinanceRules FunctioningAirportHeir { get; } = Starting(Money.FromUnits(3_000_000), startingReputation: 7_000);

    public BuildUnlocks Unlocks { get; init; } = BuildUnlocks.Default;

    public bool Offers(LoanTier tier) => tier == LoanTier.Emergency || Menu.Any(offer => offer.Tier == tier);

    public LoanOffer OfferFor(LoanTier tier) =>
        tier == LoanTier.Emergency
            ? Rescue
            : Menu.FirstOrDefault(offer => offer.Tier == tier)
                ?? throw new ArgumentOutOfRangeException(nameof(tier), tier, "No such loan offer.");

    private static FinanceRules Starting(Money funds, int startingReputation) =>
        new(
            funds,
            RunningCosts.Default,
            BuildPrices.Default,
            _menu,
            _rescue,
            GraceDays: 3,
            Reputation: ReputationRules.Default with { Start = startingReputation });
}
