using SushiAirportManager.Core.Aircraft;

namespace SushiAirportManager.Core.Airfields;

public sealed record Gate(GateId Id, string Name, TaxiNodeId StandNode, AircraftSizeClass MaxSize);
