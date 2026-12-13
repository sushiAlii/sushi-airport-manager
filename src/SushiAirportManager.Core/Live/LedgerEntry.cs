using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public abstract record LedgerEntry(FlightId Flight, SimulationTime At);
