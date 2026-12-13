using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public static class TimetableGenerator
{
    public static GeneratedFlights Generate(Timetable timetable, GeneratorCursor cursor, SimulationTime horizon)
    {
        var flights = new List<Flight>();
        var next = cursor.NextDay;

        while (next.Start <= horizon)
        {
            flights.AddRange(timetable.FlightsOnDay(next));
            next = next.Next;
        }

        return new GeneratedFlights(flights, new GeneratorCursor(next));
    }
}
