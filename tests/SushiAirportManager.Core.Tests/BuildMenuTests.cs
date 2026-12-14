using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Reputation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class BuildMenuTests
{
    private static readonly FinanceRules _rules = FinanceRules.NewCeo;
    private static readonly AircraftSizeClass[] _sizes = [AircraftSizeClass.Light, AircraftSizeClass.Medium, AircraftSizeClass.Heavy, AircraftSizeClass.Super];

    private static CashPosition Cash(long units, bool bankrupt = false) =>
        new(Money.FromUnits(units), [], 0, _rules.GraceDays, RescueAvailable: false, bankrupt);

    private static ReputationPosition Reputation(int score) => new(score, 0);

    private static IReadOnlyList<SiteEntry> Menu(Airfield? airfield = null, long cash = 10_000_000, int reputation = 10_000, bool bankrupt = false) =>
        BuildMenu.For(airfield ?? SampleAirfields.Prototype(), Cash(cash, bankrupt), Reputation(reputation), _rules);

    private static SiteEntry Entry(IReadOnlyList<SiteEntry> menu, string name) =>
        menu.Single(entry => string.Equals(entry.Site.Name, name, StringComparison.Ordinal));

    [Fact]
    public void The_menu_lists_every_site_in_master_plan_order()
    {
        Assert.Equal(["B1", "B2", "T1", "B3", "B4"], Menu().Select(entry => entry.Site.Name), StringComparer.Ordinal);
    }

    [Fact]
    public void A_fresh_airport_can_build_at_the_first_three_sites_and_the_last_two_wait_for_the_taxiway()
    {
        var menu = Menu();

        Assert.Equal(SiteState.Available, Entry(menu, "B1").State);
        Assert.Equal(SiteState.Available, Entry(menu, "B2").State);
        Assert.Equal(SiteState.Available, Entry(menu, "T1").State);
        Assert.Equal(SiteState.WaitingForTaxiway, Entry(menu, "B3").State);
        Assert.Equal(SiteState.WaitingForTaxiway, Entry(menu, "B4").State);
        Assert.Equal("Build T1 first", Entry(menu, "B3").Note);
    }

    [Fact]
    public void A_waiting_or_built_site_has_no_options()
    {
        var airfield = SampleAirfields.Prototype().With(new SiteId(1), AircraftSizeClass.Medium).Value;
        var menu = Menu(airfield);

        Assert.Empty(Entry(menu, "B3").Options);
        Assert.Empty(Entry(menu, "B1").Options);
        Assert.Equal(SiteState.Built, Entry(menu, "B1").State);
        Assert.Equal("Built", Entry(menu, "B1").Note);
    }

    [Fact]
    public void An_available_gate_site_offers_every_size_in_order_with_its_price_and_upkeep()
    {
        var options = Entry(Menu(), "B1").Options;

        Assert.Equal(_sizes.Cast<AircraftSizeClass?>(), options.Select(option => option.Size));
        Assert.Equal("Gate B1, Light: $25,000, upkeep $55/h", options[0].Label);
        Assert.Equal("Gate B1, Medium: $120,000, upkeep $145/h", options[1].Label);
        Assert.Equal("Gate B1, Heavy: $300,000, upkeep $205/h", options[2].Label);
        Assert.Equal("Gate B1, Super: $600,000, upkeep $295/h", options[3].Label);
    }

    [Fact]
    public void An_available_taxiway_site_offers_one_option_without_a_size()
    {
        var option = Assert.Single(Entry(Menu(), "T1").Options);

        Assert.Null(option.Size);
        Assert.Equal("Taxiway T1: $40,000, upkeep $45/h", option.Label);
    }

    [Fact]
    public void Building_the_taxiway_opens_the_gates_behind_it()
    {
        var airfield = SampleAirfields.Prototype().With(new SiteId(3), null).Value;
        var menu = Menu(airfield);

        Assert.Equal(SiteState.Built, Entry(menu, "T1").State);
        Assert.Equal(SiteState.Available, Entry(menu, "B3").State);
        Assert.Equal(SiteState.Available, Entry(menu, "B4").State);
    }

    [Fact]
    public void Low_reputation_blocks_the_big_gates_with_a_reason_and_leaves_the_small_ones_open()
    {
        var options = Entry(Menu(reputation: 5_000), "B1").Options;

        Assert.True(options[0].CanBuild);
        Assert.True(options[1].CanBuild);
        Assert.False(options[2].CanBuild);
        Assert.False(options[3].CanBuild);
        Assert.Equal("Needs reputation 55, the airport has 50.", options[2].Reason);
        Assert.Equal("Needs reputation 70, the airport has 50.", options[3].Reason);
        Assert.Equal(string.Empty, options[0].Reason);
    }

    [Fact]
    public void Too_little_cash_blocks_what_it_cannot_cover_and_says_how_much_it_costs()
    {
        var options = Entry(Menu(cash: 100_000), "B1").Options;

        Assert.True(options[0].CanBuild);
        Assert.False(options[1].CanBuild);
        Assert.Equal("Costs $120,000 but the airport has $100,000.", options[1].Reason);
    }

    [Fact]
    public void A_bankrupt_airport_cannot_build_anything()
    {
        var menu = Menu(bankrupt: true);

        Assert.All(menu.SelectMany(entry => entry.Options), option =>
        {
            Assert.False(option.CanBuild);
            Assert.Equal("The airport is bankrupt, so nothing can be changed.", option.Reason);
        });
    }

    [Theory]
    [InlineData(10_000_000, 10_000)]
    [InlineData(10_000_000, 5_000)]
    [InlineData(100_000, 10_000)]
    [InlineData(100_000, 5_000)]
    [InlineData(0, 0)]
    public void Every_option_agrees_with_the_build_check(long cash, int reputation)
    {
        var airfield = SampleAirfields.Prototype();

        foreach (var option in Menu(airfield, cash, reputation).SelectMany(entry => entry.Options.Select(option => (entry.Site, option))))
        {
            var checkedResult = BuildChecker.Check(airfield, option.Site.Id, option.option.Size, _rules, Money.FromUnits(cash), reputation);

            Assert.Equal(checkedResult.IsSuccess, option.option.CanBuild);
            Assert.Equal(checkedResult.IsSuccess, option.option.Reason.Length == 0);
        }
    }

    [Fact]
    public void A_site_whose_spur_would_break_the_layout_is_listed_as_blocked_with_the_reason()
    {
        var broken = new BuildSite(new SiteId(1), SiteKind.Taxiway, "X", new TaxiNodeId(9), new TaxiNodeId(2), SimulationTime.Zero);
        var draft = new AirfieldDraft(
            [new TaxiNodeId(1), new TaxiNodeId(2)],
            [new Runway(new RunwayId(1), "09", new TaxiNodeId(1))],
            [new Gate(new GateId(1), "A1", new TaxiNodeId(2), AircraftSizeClass.Medium)],
            [new TaxiEdge(new TaxiNodeId(1), new TaxiNodeId(2), SimulationTime.FromSeconds(10))],
            [broken]);

        var option = Assert.Single(Assert.Single(Menu(Airfield.Create(draft).Value)).Options);

        Assert.False(option.CanBuild);
        Assert.Equal("That would break the airfield layout.", option.Reason);
        Assert.Equal("Taxiway X", option.Label);
    }

    [Fact]
    public void Building_the_menu_never_changes_the_airfield()
    {
        var airfield = SampleAirfields.Prototype();

        Menu(airfield);

        Assert.Equal(4, airfield.Gates.Count);
        Assert.All(airfield.Sites, site => Assert.False(airfield.IsBuilt(site.Id)));
    }
}
