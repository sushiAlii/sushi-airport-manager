using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Airfields;

public sealed record TaxiEdge(TaxiNodeId From, TaxiNodeId To, SimulationTime TravelTime);
