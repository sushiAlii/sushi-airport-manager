using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public static class TimetableGenerator
{
    private const int MaxDaysPerCall = 366;

    public static GeneratedFlights Generate(Timetable timetable, GeneratorCursor cursor, SimulationTime horizon)
    {
        var next = cursor.NextDay;
        var firstDayRefused = new SimulationDay(next.Value + MaxDaysPerCall);

        if (horizon >= firstDayRefused.Start)
        {
            throw new ArgumentOutOfRangeException(nameof(horizon), horizon, "The horizon is more than a year past the cursor.");
        }

        var flights = new List<Flight>();

        while (next.Start <= horizon)
        {
            flights.AddRange(timetable.FlightsOnDay(next));
            next = next.Next;
        }

        return new GeneratedFlights(flights, new GeneratorCursor(next));
    }
}
