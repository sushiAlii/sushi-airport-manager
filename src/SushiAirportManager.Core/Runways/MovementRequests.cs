using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Core.Runways;

public static class MovementRequests
{
    public static IReadOnlyList<MovementRequest> For(Schedule schedule) =>
        [
            .. schedule.Flights
                .SelectMany(RequestsOf)
                .OrderBy(request => request.RequestedAt)
                .ThenBy(request => request.Kind)
                .ThenBy(request => request.Flight.Value),
        ];

    private static IEnumerable<MovementRequest> RequestsOf(Flight flight) =>
        [
            new MovementRequest(flight.Id, MovementKind.Arrival, flight.Size, flight.Arrival),
            new MovementRequest(flight.Id, MovementKind.Departure, flight.Size, flight.Departure),
        ];
}
