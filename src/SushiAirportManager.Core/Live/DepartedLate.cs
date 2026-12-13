using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed record DepartedLate(FlightId Flight, SimulationTime At, SimulationTime Delay, IReadOnlyList<DelaySegment> Causes)
    : LedgerEntry(Flight, At);
