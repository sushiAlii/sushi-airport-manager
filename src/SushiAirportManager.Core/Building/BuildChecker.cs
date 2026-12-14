using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Building;

public static class BuildChecker
{
    public static Result<BuildQuote, SiteIssue> Quote(Airfield airfield, SiteId site, AircraftSizeClass? gateSize, FinanceRules rules)
    {
        ArgumentNullException.ThrowIfNull(airfield);
        ArgumentNullException.ThrowIfNull(rules);

        var grown = airfield.With(site, gateSize);

        return grown.IsSuccess
            ? Result<BuildQuote, SiteIssue>.Success(QuoteFor(airfield, site, gateSize, rules, grown.Value))
            : Result<BuildQuote, SiteIssue>.Failure(grown.Error);
    }

    public static Result<BuildQuote, BuildIssue> Check(
        Airfield airfield,
        SiteId site,
        AircraftSizeClass? gateSize,
        FinanceRules rules,
        Money balance,
        int reputation)
    {
        var quoted = Quote(airfield, site, gateSize, rules);

        return quoted.IsSuccess
            ? Affordable(quoted.Value, balance, reputation)
            : Result<BuildQuote, BuildIssue>.Failure(new SiteRefused(quoted.Error));
    }

    private static Result<BuildQuote, BuildIssue> Affordable(BuildQuote quote, Money balance, int reputation) =>
        quote switch
        {
            _ when reputation < quote.ReputationNeeded =>
                Result<BuildQuote, BuildIssue>.Failure(new NeedsReputation(quote.ReputationNeeded, reputation)),
            _ when balance < quote.Price =>
                Result<BuildQuote, BuildIssue>.Failure(new CannotAfford(quote.Price, balance)),
            _ => Result<BuildQuote, BuildIssue>.Success(quote),
        };

    private static BuildQuote QuoteFor(Airfield airfield, SiteId id, AircraftSizeClass? gateSize, FinanceRules rules, Airfield grown)
    {
        var site = airfield.Sites.First(candidate => candidate.Id == id);
        var upkeep = rules.Costs.HourlyFor(grown).Minus(rules.Costs.HourlyFor(airfield));

        return site.Kind switch
        {
            SiteKind.Gate => new BuildQuote(
                site,
                rules.Prices.GatePriceFor(gateSize!.Value),
                upkeep,
                rules.Unlocks.GateRequirementFor(gateSize.Value),
                grown),
            SiteKind.Taxiway => new BuildQuote(site, rules.Prices.Taxiway, upkeep, rules.Unlocks.Taxiway, grown),
            _ => throw new ArgumentOutOfRangeException(nameof(id), site.Kind, "Unknown site kind."),
        };
    }
}
