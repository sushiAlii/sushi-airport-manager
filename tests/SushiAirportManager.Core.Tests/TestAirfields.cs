using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal static class TestAirfields
{
    public static Airfield TwoRunways()
    {
        var firstThreshold = new TaxiNodeId(1);
        var secondThreshold = new TaxiNodeId(2);
        var junction = new TaxiNodeId(3);
        var stand = new TaxiNodeId(4);

        return Airfield.Create(new AirfieldDraft(
            Nodes: [firstThreshold, secondThreshold, junction, stand],
            Runways:
            [
                new Runway(new RunwayId(1), "09L", firstThreshold),
                new Runway(new RunwayId(2), "09R", secondThreshold),
            ],
            Gates: [new Gate(new GateId(1), "G1", stand, AircraftSizeClass.Super)],
            Edges:
            [
                Taxiway(firstThreshold, junction),
                Taxiway(secondThreshold, junction),
                Taxiway(junction, stand),
            ])).Value;
    }

    private static TaxiEdge Taxiway(TaxiNodeId from, TaxiNodeId to) =>
        new(from, to, SimulationTime.FromSeconds(30));
}
