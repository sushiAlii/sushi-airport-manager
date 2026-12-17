using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

public static class SampleAirfields
{
    public static Airfield Prototype()
    {
        var threshold = new TaxiNodeId(1);
        var northJunction = new TaxiNodeId(2);
        var southJunction = new TaxiNodeId(3);
        var firstStand = new TaxiNodeId(4);
        var secondStand = new TaxiNodeId(5);
        var thirdStand = new TaxiNodeId(6);
        var fourthStand = new TaxiNodeId(7);

        var draft = new AirfieldDraft(
            Nodes: [threshold, northJunction, southJunction, firstStand, secondStand, thirdStand, fourthStand],
            Runways: [new Runway(new RunwayId(1), "09", threshold)],
            Gates:
            [
                new Gate(new GateId(1), "A1", firstStand, AircraftSizeClass.Medium),
                new Gate(new GateId(2), "A2", secondStand, AircraftSizeClass.Medium),
                new Gate(new GateId(3), "A3", thirdStand, AircraftSizeClass.Heavy),
                new Gate(new GateId(4), "A4", fourthStand, AircraftSizeClass.Super),
            ],
            Edges:
            [
                Taxiway(threshold, northJunction, 30),
                Taxiway(northJunction, southJunction, 20),
                Taxiway(northJunction, firstStand, 25),
                Taxiway(northJunction, secondStand, 25),
                Taxiway(southJunction, thirdStand, 25),
                Taxiway(southJunction, fourthStand, 25),
            ],
            Sites: MasterPlan(northJunction, southJunction));

        return Airfield.Create(draft).Value;
    }

    private static BuildSite[] MasterPlan(TaxiNodeId northJunction, TaxiNodeId southJunction)
    {
        var northApron = new TaxiNodeId(10);

        return
        [
            new BuildSite(new SiteId(1), SiteKind.Gate, "B1", new TaxiNodeId(8), northJunction, SimulationTime.FromSeconds(25)),
            new BuildSite(new SiteId(2), SiteKind.Gate, "B2", new TaxiNodeId(9), southJunction, SimulationTime.FromSeconds(25)),
            new BuildSite(new SiteId(3), SiteKind.Taxiway, "T1", northApron, northJunction, SimulationTime.FromSeconds(20)),
            new BuildSite(new SiteId(4), SiteKind.Gate, "B3", new TaxiNodeId(11), northApron, SimulationTime.FromSeconds(25)),
            new BuildSite(new SiteId(5), SiteKind.Gate, "B4", new TaxiNodeId(12), northApron, SimulationTime.FromSeconds(25)),
        ];
    }

    private static TaxiEdge Taxiway(TaxiNodeId from, TaxiNodeId to, double seconds) =>
        new(from, to, SimulationTime.FromSeconds(seconds));
}
