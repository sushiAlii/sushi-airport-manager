using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Core.Airlines;

public sealed record AirlineStanding(AirlineId Airline, int Satisfaction);
