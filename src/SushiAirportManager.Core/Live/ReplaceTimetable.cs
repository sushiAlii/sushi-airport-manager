using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Core.Live;

public sealed record ReplaceTimetable(Timetable Timetable) : AirportCommand;
