using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Core.Airlines;

public sealed record StandingChange(
    AirlineId Airline,
    int Before,
    int After,
    double Punctuality,
    int Diversions,
    bool HitByGridlock,
    bool Left);
