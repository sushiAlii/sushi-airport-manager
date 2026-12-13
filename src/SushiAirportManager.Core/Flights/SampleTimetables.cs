namespace SushiAirportManager.Core.Flights;

public static class SampleTimetables
{
    public static Timetable MorningRush()
    {
        var schedule = SampleSchedules.MorningRush();

        return Timetable.Create(
            schedule.Flights.Select(flight => new TimetableSlot(
                new SlotId(flight.Id.Value),
                flight.Airline,
                flight.Size,
                flight.Gate,
                flight.Arrival,
                flight.Departure)),
            schedule.Airfield).Value;
    }
}
