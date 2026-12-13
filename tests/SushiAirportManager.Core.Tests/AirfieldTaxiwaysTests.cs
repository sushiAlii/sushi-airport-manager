using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Tests;

public sealed class AirfieldTaxiwaysTests
{
    private static (int From, int To) Link(TaxiEdge taxiway) => (taxiway.From.Value, taxiway.To.Value);

    [Fact]
    public void The_prototype_airfield_lists_each_of_its_six_taxiways()
    {
        var links = SampleAirfields.Prototype().Taxiways.Select(Link).Order();

        Assert.Equal([(1, 2), (2, 3), (2, 4), (2, 5), (3, 6), (3, 7)], links);
    }

    [Fact]
    public void An_airfield_lists_exactly_the_taxiways_it_was_drawn_with()
    {
        var airfield = TestAirfields.ManyGates(3);

        Assert.Equal(4, airfield.Taxiways.Count);
        Assert.All(airfield.Taxiways, taxiway => Assert.Contains(taxiway.From, airfield.Nodes));
        Assert.All(airfield.Taxiways, taxiway => Assert.Contains(taxiway.To, airfield.Nodes));
    }
}
