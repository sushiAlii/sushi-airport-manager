using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Reputation;

public sealed record ReputationChange(SimulationTime At, FlightId Flight, ReputationReason Reason, int Delta);
