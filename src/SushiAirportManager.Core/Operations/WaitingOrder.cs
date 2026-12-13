using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Core.Operations;

public sealed record WaitingOrder(
    IReadOnlyList<FlightId> Arrivals,
    IReadOnlyList<FlightId> Departures,
    IReadOnlyList<FlightId> ForGates);
