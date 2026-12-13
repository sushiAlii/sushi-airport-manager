using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed record FlightDiverted(FlightId Flight, SimulationTime At, IReadOnlyList<DelaySegment> Causes)
    : LedgerEntry(Flight, At);
