using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class SiteEntryTextTests
{
    private static SiteEntry Entry(SiteKind kind, string name, SiteState state, string note = "") =>
        new(
            new BuildSite(new SiteId(1), kind, name, new TaxiNodeId(8), new TaxiNodeId(2), SimulationTime.FromSeconds(25)),
            state,
            note,
            []);

    [Fact]
    public void An_available_gate_site_reads_as_available()
    {
        Assert.Equal("Gate B1: available", SiteEntryText.RowLine(Entry(SiteKind.Gate, "B1", SiteState.Available)));
    }

    [Fact]
    public void An_available_taxiway_site_names_itself_a_taxiway()
    {
        Assert.Equal("Taxiway T1: available", SiteEntryText.RowLine(Entry(SiteKind.Taxiway, "T1", SiteState.Available)));
    }

    [Fact]
    public void A_built_site_reads_as_built()
    {
        Assert.Equal("Gate B1: built", SiteEntryText.RowLine(Entry(SiteKind.Gate, "B1", SiteState.Built, "Built")));
    }

    [Fact]
    public void A_waiting_site_shows_what_it_waits_for()
    {
        var entry = Entry(SiteKind.Gate, "B3", SiteState.WaitingForTaxiway, "Build T1 first");

        Assert.Equal("Gate B3: Build T1 first", SiteEntryText.RowLine(entry));
    }
}
