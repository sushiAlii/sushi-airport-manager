namespace SushiAirportManager.Core.Airfields;

public sealed record Runway(RunwayId Id, string Designator, TaxiNodeId ThresholdNode);
