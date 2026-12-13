using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

public sealed record FlightMilestone(FlightId Flight, MilestoneKind Kind, SimulationTime At);
