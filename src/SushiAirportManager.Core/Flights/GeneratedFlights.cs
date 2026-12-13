namespace SushiAirportManager.Core.Flights;

public sealed record GeneratedFlights(IReadOnlyList<Flight> Flights, GeneratorCursor Cursor);
