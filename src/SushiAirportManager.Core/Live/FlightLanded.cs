using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed record FlightLanded(FlightId Flight, SimulationTime At, AircraftSizeClass Size) : LedgerEntry(Flight, At);
