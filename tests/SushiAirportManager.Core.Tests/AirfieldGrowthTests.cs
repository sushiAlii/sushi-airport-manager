using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirfieldGrowthTests
{
    private static readonly SiteId _firstGate = new(1);
    private static readonly SiteId _secondGate = new(2);
    private static readonly SiteId _northTaxiway = new(3);
    private static readonly SiteId _northGate = new(4);
    private static readonly SiteId _farNorthGate = new(5);

    private static TaxiNodeId Node(int value) => new(value);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static Airfield Build(Airfield airfield, SiteId site, AircraftSizeClass? size = null)
    {
        var result = airfield.With(site, size);

        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static SiteIssue IssueOf(Airfield airfield, SiteId site, AircraftSizeClass? size = null)
    {
        var result = airfield.With(site, size);

        Assert.False(result.IsSuccess);
        return result.Error;
    }

    [Fact]
    public void The_prototype_has_a_master_plan_of_five_sites_on_reserved_nodes()
    {
        var airfield = SampleAirfields.Prototype();

        Assert.Equal(
            [
                new BuildSite(_firstGate, SiteKind.Gate, "B1", Node(8), Node(2), Seconds(25)),
                new BuildSite(_secondGate, SiteKind.Gate, "B2", Node(9), Node(3), Seconds(25)),
                new BuildSite(_northTaxiway, SiteKind.Taxiway, "T1", Node(10), Node(2), Seconds(20)),
                new BuildSite(_northGate, SiteKind.Gate, "B3", Node(11), Node(10), Seconds(25)),
                new BuildSite(_farNorthGate, SiteKind.Gate, "B4", Node(12), Node(10), Seconds(25)),
            ],
            airfield.Sites);
        Assert.DoesNotContain(airfield.Sites, site => airfield.Nodes.Contains(site.Node));
        Assert.All(airfield.Sites, site => Assert.False(airfield.IsBuilt(site.Id)));
    }

    [Fact]
    public void A_site_is_available_only_while_the_node_it_connects_to_exists()
    {
        var airfield = SampleAirfields.Prototype();

        Assert.True(airfield.IsAvailable(_firstGate));
        Assert.True(airfield.IsAvailable(_secondGate));
        Assert.True(airfield.IsAvailable(_northTaxiway));
        Assert.False(airfield.IsAvailable(_northGate));
        Assert.False(airfield.IsAvailable(_farNorthGate));
    }

    [Fact]
    public void An_unknown_site_is_neither_built_nor_available()
    {
        var airfield = SampleAirfields.Prototype();

        Assert.False(airfield.IsBuilt(new SiteId(99)));
        Assert.False(airfield.IsAvailable(new SiteId(99)));
    }

    [Fact]
    public void A_draft_without_sites_has_an_empty_master_plan()
    {
        var draft = new AirfieldDraft(
            [Node(1), Node(2)],
            [new Runway(new RunwayId(1), "09", Node(1))],
            [new Gate(new GateId(1), "A1", Node(2), AircraftSizeClass.Medium)],
            [new TaxiEdge(Node(1), Node(2), Seconds(10))]);

        Assert.Empty(Airfield.Create(draft).Value.Sites);
    }

    [Fact]
    public void Building_a_gate_site_adds_its_stand_its_spur_and_the_gate_with_the_chosen_size()
    {
        var before = SampleAirfields.Prototype();

        var after = Build(before, _firstGate, AircraftSizeClass.Heavy);

        Assert.Contains(Node(8), after.Nodes);
        Assert.Equal(new Gate(new GateId(5), "B1", Node(8), AircraftSizeClass.Heavy), after.Gates[^1]);
        Assert.Contains(new TaxiEdge(Node(2), Node(8), Seconds(25)), after.Taxiways);
        Assert.Equal(before.Gates.Count + 1, after.Gates.Count);
        Assert.Equal(before.Taxiways.Count + 1, after.Taxiways.Count);
        Assert.Equal(before.Nodes.Count + 1, after.Nodes.Count);
        Assert.Equal(before.Runways, after.Runways);
    }

    [Fact]
    public void Building_leaves_the_airfield_it_started_from_unchanged()
    {
        var before = SampleAirfields.Prototype();

        Build(before, _firstGate, AircraftSizeClass.Medium);

        Assert.Equal(4, before.Gates.Count);
        Assert.False(before.IsBuilt(_firstGate));
    }

    [Fact]
    public void Each_new_gate_takes_the_next_free_gate_id()
    {
        var airfield = Build(Build(SampleAirfields.Prototype(), _firstGate, AircraftSizeClass.Medium), _secondGate, AircraftSizeClass.Light);

        Assert.Equal([1, 2, 3, 4, 5, 6], airfield.Gates.Select(gate => gate.Id.Value));
        Assert.Equal(AircraftSizeClass.Light, airfield.Gates[^1].MaxSize);
        Assert.Equal("B2", airfield.Gates[^1].Name);
    }

    [Fact]
    public void Building_a_taxiway_site_adds_a_junction_and_a_spur_but_no_gate()
    {
        var before = SampleAirfields.Prototype();

        var after = Build(before, _northTaxiway);

        Assert.Contains(Node(10), after.Nodes);
        Assert.Contains(new TaxiEdge(Node(2), Node(10), Seconds(20)), after.Taxiways);
        Assert.Equal(before.Gates, after.Gates);
    }

    [Fact]
    public void A_taxiway_site_ignores_a_gate_size()
    {
        var airfield = Build(SampleAirfields.Prototype(), _northTaxiway, AircraftSizeClass.Super);

        Assert.Equal(4, airfield.Gates.Count);
    }

    [Fact]
    public void Building_the_north_taxiway_opens_the_gate_sites_behind_it()
    {
        var airfield = Build(SampleAirfields.Prototype(), _northTaxiway);

        Assert.True(airfield.IsBuilt(_northTaxiway));
        Assert.False(airfield.IsAvailable(_northTaxiway));
        Assert.True(airfield.IsAvailable(_northGate));
        Assert.True(airfield.IsAvailable(_farNorthGate));
    }

    [Fact]
    public void A_built_site_is_reported_as_built_and_its_sibling_sites_are_untouched()
    {
        var airfield = Build(SampleAirfields.Prototype(), _firstGate, AircraftSizeClass.Medium);

        Assert.True(airfield.IsBuilt(_firstGate));
        Assert.False(airfield.IsAvailable(_firstGate));
        Assert.False(airfield.IsBuilt(_secondGate));
        Assert.Equal(SampleAirfields.Prototype().Sites, airfield.Sites);
    }

    [Fact]
    public void An_unknown_site_is_refused()
    {
        Assert.Equal(new UnknownSite(new SiteId(99)), IssueOf(SampleAirfields.Prototype(), new SiteId(99), AircraftSizeClass.Medium));
    }

    [Fact]
    public void A_site_cannot_be_built_twice()
    {
        var airfield = Build(SampleAirfields.Prototype(), _firstGate, AircraftSizeClass.Medium);

        Assert.Equal(new SiteAlreadyBuilt(_firstGate), IssueOf(airfield, _firstGate, AircraftSizeClass.Medium));
    }

    [Fact]
    public void A_site_behind_a_taxiway_that_is_not_built_yet_is_refused()
    {
        Assert.Equal(new SiteNotConnected(_northGate, Node(10)), IssueOf(SampleAirfields.Prototype(), _northGate, AircraftSizeClass.Medium));
    }

    [Fact]
    public void A_gate_size_that_is_not_a_real_size_is_treated_as_missing()
    {
        Assert.Equal(new GateSizeRequired(_firstGate), IssueOf(SampleAirfields.Prototype(), _firstGate, (AircraftSizeClass)99));
    }

    [Fact]
    public void A_gate_site_needs_a_size()
    {
        Assert.Equal(new GateSizeRequired(_firstGate), IssueOf(SampleAirfields.Prototype(), _firstGate));
    }

    [Fact]
    public void The_layout_checks_still_apply_so_a_broken_site_is_refused_with_its_reasons()
    {
        var broken = new BuildSite(new SiteId(1), SiteKind.Taxiway, "X", Node(9), Node(2), SimulationTime.Zero);
        var draft = new AirfieldDraft(
            [Node(1), Node(2)],
            [new Runway(new RunwayId(1), "09", Node(1))],
            [new Gate(new GateId(1), "A1", Node(2), AircraftSizeClass.Medium)],
            [new TaxiEdge(Node(1), Node(2), Seconds(10))],
            [broken]);
        var airfield = Airfield.Create(draft).Value;

        var issue = Assert.IsType<LayoutBroken>(IssueOf(airfield, broken.Id));

        Assert.Contains(new NonPositiveTravelTime(new TaxiEdge(Node(2), Node(9), SimulationTime.Zero)), issue.Issues);
    }

    [Fact]
    public void Building_never_changes_the_taxi_time_between_the_nodes_that_already_existed()
    {
        var before = SampleAirfields.Prototype();
        var after = Build(
            Build(
                Build(Build(Build(before, _firstGate, AircraftSizeClass.Medium), _secondGate, AircraftSizeClass.Medium), _northTaxiway),
                _northGate,
                AircraftSizeClass.Heavy),
            _farNorthGate,
            AircraftSizeClass.Light);

        foreach (var from in before.Nodes)
        {
            foreach (var to in before.Nodes)
            {
                Assert.Equal(before.ShortestTaxiTime(from, to), after.ShortestTaxiTime(from, to));
            }
        }
    }

    [Fact]
    public void A_new_gate_can_be_reached_from_the_runway_over_its_spur()
    {
        var airfield = Build(Build(SampleAirfields.Prototype(), _northTaxiway), _northGate, AircraftSizeClass.Medium);

        Assert.Equal(Seconds(75), airfield.ShortestTaxiTime(Node(1), Node(11)));
    }
}
