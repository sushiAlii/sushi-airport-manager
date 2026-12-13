using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed record FlightDiverted(FlightId Flight, SimulationTime At, AircraftSizeClass Size, IReadOnlyList<DelaySegment> Causes)
    : LedgerEntry(Flight, At);
