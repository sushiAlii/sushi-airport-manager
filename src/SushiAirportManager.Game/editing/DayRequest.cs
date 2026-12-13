using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Game.Editing;

public sealed record DayRequest(Schedule Schedule, ulong Seed, bool Calm);
