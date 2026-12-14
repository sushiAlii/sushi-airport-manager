using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Tests;

public sealed class BuildCheckTests
{
    private static readonly FinanceRules _rules = FinanceRules.NewCeo;
    private static readonly Money _rich = Money.FromUnits(10_000_000);
    private static readonly SiteId _firstGate = new(1);
    private static readonly SiteId _northTaxiway = new(3);
    private static readonly SiteId _northGate = new(4);

    private static Result<BuildQuote, BuildIssue> Check(
        SiteId site,
        AircraftSizeClass? size = null,
        Money? balance = null,
        int reputation = 10_000,
        FinanceRules? rules = null) =>
        BuildChecker.Check(SampleAirfields.Prototype(), site, size, rules ?? _rules, balance ?? _rich, reputation);

    private static BuildIssue IssueOf(Result<BuildQuote, BuildIssue> result)
    {
        Assert.False(result.IsSuccess);
        return result.Error;
    }

    [Fact]
    public void A_gate_quote_prices_the_gate_by_size_and_adds_the_gate_and_its_spur_to_the_upkeep()
    {
        var airfield = SampleAirfields.Prototype();

        var quote = Check(_firstGate, AircraftSizeClass.Heavy).Value;

        Assert.Equal(Money.FromUnits(300_000), quote.Price);
        Assert.Equal(_rules.Prices.GatePriceFor(AircraftSizeClass.Heavy), quote.Price);
        Assert.Equal(Money.FromUnits(205), quote.HourlyUpkeep);
        Assert.Equal(_rules.Costs.HourlyFor(quote.Airfield).Minus(_rules.Costs.HourlyFor(airfield)), quote.HourlyUpkeep);
        Assert.Equal(airfield.Gates.Count + 1, quote.Airfield.Gates.Count);
    }

    [Fact]
    public void A_taxiway_quote_uses_the_taxiway_price_and_one_more_taxiway_of_upkeep()
    {
        var quote = Check(_northTaxiway).Value;

        Assert.Equal(_rules.Prices.Taxiway, quote.Price);
        Assert.Equal(_rules.Costs.TaxiwayPerHour, quote.HourlyUpkeep);
        Assert.Equal(SampleAirfields.Prototype().Gates.Count, quote.Airfield.Gates.Count);
    }

    [Fact]
    public void Checking_never_changes_the_airfield_that_was_passed_in()
    {
        var airfield = SampleAirfields.Prototype();

        BuildChecker.Check(airfield, _firstGate, AircraftSizeClass.Super, _rules, _rich, 10_000);

        Assert.Equal(4, airfield.Gates.Count);
        Assert.False(airfield.IsBuilt(_firstGate));
    }

    [Theory]
    [InlineData(AircraftSizeClass.Heavy, 5_499, false)]
    [InlineData(AircraftSizeClass.Heavy, 5_500, true)]
    [InlineData(AircraftSizeClass.Super, 6_999, false)]
    [InlineData(AircraftSizeClass.Super, 7_000, true)]
    [InlineData(AircraftSizeClass.Light, 0, true)]
    [InlineData(AircraftSizeClass.Medium, 0, true)]
    public void A_gate_needs_the_reputation_for_its_size_and_exactly_that_is_enough(AircraftSizeClass size, int reputation, bool allowed)
    {
        var result = Check(_firstGate, size, reputation: reputation);

        Assert.Equal(allowed, result.IsSuccess);

        if (!allowed)
        {
            Assert.Equal(new NeedsReputation(_rules.Unlocks.GateRequirementFor(size), reputation), result.Error);
        }
    }

    [Fact]
    public void A_taxiway_needs_no_reputation_at_the_default_unlocks() =>
        Assert.True(Check(_northTaxiway, reputation: 0).IsSuccess);

    [Fact]
    public void A_stricter_set_of_unlocks_is_respected()
    {
        var strict = _rules with { Unlocks = BuildUnlocks.Default with { Taxiway = 3_000 } };

        Assert.Equal(new NeedsReputation(3_000, 2_999), IssueOf(Check(_northTaxiway, reputation: 2_999, rules: strict)));
        Assert.True(Check(_northTaxiway, reputation: 3_000, rules: strict).IsSuccess);
    }

    [Fact]
    public void The_balance_must_cover_the_price_and_exactly_the_price_is_enough()
    {
        var price = _rules.Prices.GatePriceFor(AircraftSizeClass.Medium);
        var short_ = price.Minus(new Money(1));

        Assert.Equal(new CannotAfford(price, short_), IssueOf(Check(_firstGate, AircraftSizeClass.Medium, balance: short_)));
        Assert.True(Check(_firstGate, AircraftSizeClass.Medium, balance: price).IsSuccess);
    }

    [Fact]
    public void A_negative_balance_cannot_build_anything()
    {
        Assert.IsType<CannotAfford>(IssueOf(Check(_northTaxiway, balance: Money.FromUnits(-1))));
    }

    [Fact]
    public void Site_problems_are_reported_before_reputation_and_money()
    {
        Assert.Equal(
            new SiteRefused(new UnknownSite(new SiteId(99))),
            IssueOf(Check(new SiteId(99), AircraftSizeClass.Super, balance: Money.Zero, reputation: 0)));
        Assert.Equal(
            new SiteRefused(new SiteNotConnected(_northGate, new TaxiNodeId(10))),
            IssueOf(Check(_northGate, AircraftSizeClass.Super, balance: Money.Zero, reputation: 0)));
        Assert.Equal(
            new SiteRefused(new GateSizeRequired(_firstGate)),
            IssueOf(Check(_firstGate, size: null, balance: Money.Zero, reputation: 0)));
    }

    [Fact]
    public void Reputation_is_reported_before_money()
    {
        var issue = IssueOf(Check(_firstGate, AircraftSizeClass.Super, balance: Money.Zero, reputation: 5_000));

        Assert.Equal(new NeedsReputation(7_000, 5_000), issue);
    }

    [Fact]
    public void A_site_that_is_already_built_is_refused_against_the_grown_airfield()
    {
        var grown = SampleAirfields.Prototype().With(_firstGate, AircraftSizeClass.Medium).Value;

        var result = BuildChecker.Check(grown, _firstGate, AircraftSizeClass.Medium, _rules, _rich, 10_000);

        Assert.Equal(new SiteRefused(new SiteAlreadyBuilt(_firstGate)), IssueOf(result));
    }
}
