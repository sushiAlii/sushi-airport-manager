using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Reputation;

namespace SushiAirportManager.Core.Building;

public static class BuildMenu
{
    private const string BuiltNote = "Built";

    public static IReadOnlyList<SiteEntry> For(Airfield airfield, CashPosition cash, ReputationPosition reputation, FinanceRules rules)
    {
        ArgumentNullException.ThrowIfNull(airfield);
        ArgumentNullException.ThrowIfNull(cash);
        ArgumentNullException.ThrowIfNull(reputation);
        ArgumentNullException.ThrowIfNull(rules);

        return [.. airfield.Sites.Select(site => EntryFor(airfield, site, cash, reputation, rules))];
    }

    private static SiteEntry EntryFor(Airfield airfield, BuildSite site, CashPosition cash, ReputationPosition reputation, FinanceRules rules) =>
        airfield switch
        {
            _ when airfield.IsBuilt(site.Id) => new SiteEntry(site, SiteState.Built, BuiltNote, []),
            _ when airfield.IsAvailable(site.Id) => new SiteEntry(site, SiteState.Available, string.Empty, OptionsFor(airfield, site, cash, reputation, rules)),
            _ => new SiteEntry(site, SiteState.WaitingForTaxiway, WaitingNote(airfield, site), []),
        };

    private static string WaitingNote(Airfield airfield, BuildSite site) =>
        airfield.Sites.FirstOrDefault(candidate => candidate.Node == site.ConnectedTo) is { } needed
            ? $"Build {needed.Name} first"
            : "Not connected yet";

    private static BuildOption[] OptionsFor(Airfield airfield, BuildSite site, CashPosition cash, ReputationPosition reputation, FinanceRules rules) =>
        site.Kind switch
        {
            SiteKind.Gate => [.. Enum.GetValues<AircraftSizeClass>().Select(size => OptionFor(airfield, site, size, cash, reputation, rules))],
            SiteKind.Taxiway => [OptionFor(airfield, site, null, cash, reputation, rules)],
            _ => throw new ArgumentOutOfRangeException(nameof(site), site.Kind, "Unknown site kind."),
        };

    private static BuildOption OptionFor(
        Airfield airfield,
        BuildSite site,
        AircraftSizeClass? size,
        CashPosition cash,
        ReputationPosition reputation,
        FinanceRules rules)
    {
        var quoted = BuildChecker.Quote(airfield, site.Id, size, rules);
        var refusal = RefusalFor(airfield, site, size, cash, reputation, rules);
        var label = quoted.IsSuccess ? LabelFor(quoted.Value, size) : PlainLabel(site, size);

        return new BuildOption(size, label, refusal.Length == 0, refusal);
    }

    private static string PlainLabel(BuildSite site, AircraftSizeClass? size) =>
        size is { } gateSize ? $"Gate {site.Name}, {gateSize}" : $"Taxiway {site.Name}";

    private static string RefusalFor(
        Airfield airfield,
        BuildSite site,
        AircraftSizeClass? size,
        CashPosition cash,
        ReputationPosition reputation,
        FinanceRules rules)
    {
        if (cash.IsBankrupt)
        {
            return BuildIssueText.Bankrupt;
        }

        var result = BuildChecker.Check(airfield, site.Id, size, rules, cash.Balance, reputation.Score);

        return result.IsSuccess ? string.Empty : BuildIssueText.Describe(result.Error);
    }

    private static string LabelFor(BuildQuote quote, AircraftSizeClass? size)
    {
        var price = MoneyText.Format(quote.Price);
        var upkeep = MoneyText.Format(quote.HourlyUpkeep);

        return size is { } gateSize
            ? $"Gate {quote.Site.Name}, {gateSize}: {price}, upkeep {upkeep}/h"
            : $"Taxiway {quote.Site.Name}: {price}, upkeep {upkeep}/h";
    }
}
