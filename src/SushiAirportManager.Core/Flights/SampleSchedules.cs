using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public static class SampleSchedules
{
    public static Schedule Prototype() =>
        Schedule.Create(
            [
                Visit(1, 1, AircraftSizeClass.Light, 1, 6, 0, 6, 30),
                Visit(2, 2, AircraftSizeClass.Medium, 1, 6, 40, 7, 40),
                Visit(3, 1, AircraftSizeClass.Medium, 1, 8, 0, 9, 0),
                Visit(4, 2, AircraftSizeClass.Medium, 2, 6, 10, 7, 20),
                Visit(5, 3, AircraftSizeClass.Light, 2, 7, 30, 8, 0),
                Visit(6, 1, AircraftSizeClass.Medium, 2, 8, 20, 9, 30),
                Visit(7, 3, AircraftSizeClass.Heavy, 3, 6, 30, 8, 20),
                Visit(8, 2, AircraftSizeClass.Heavy, 3, 8, 40, 10, 20),
                Visit(9, 3, AircraftSizeClass.Super, 4, 7, 0, 9, 20),
            ],
            SampleAirfields.Prototype()).Value;

    public static Schedule MorningRush() =>
        Schedule.Create(
            [
                Visit(1, 1, AircraftSizeClass.Medium, 1, 6, 0, 7, 0),
                Visit(2, 2, AircraftSizeClass.Medium, 2, 6, 0, 7, 0),
                Visit(3, 3, AircraftSizeClass.Heavy, 3, 6, 0, 7, 40),
                Visit(4, 1, AircraftSizeClass.Light, 4, 6, 0, 6, 45),
                Visit(5, 2, AircraftSizeClass.Medium, 1, 8, 0, 9, 0),
                Visit(6, 3, AircraftSizeClass.Medium, 2, 8, 0, 9, 0),
                Visit(7, 1, AircraftSizeClass.Heavy, 3, 8, 0, 9, 40),
                Visit(8, 2, AircraftSizeClass.Medium, 4, 8, 0, 9, 0),
                Visit(9, 3, AircraftSizeClass.Medium, 1, 10, 0, 11, 0),
                Visit(10, 1, AircraftSizeClass.Medium, 2, 10, 0, 11, 0),
                Visit(11, 2, AircraftSizeClass.Heavy, 3, 10, 0, 11, 40),
                Visit(12, 3, AircraftSizeClass.Super, 4, 10, 0, 12, 0),
            ],
            SampleAirfields.Prototype()).Value;

    private static Flight Visit(
        int id,
        int airline,
        AircraftSizeClass size,
        int gate,
        int arrivalHour,
        int arrivalMinute,
        int departureHour,
        int departureMinute) =>
        new(
            new FlightId(id),
            new AirlineId(airline),
            size,
            new GateId(gate),
            ClockTime(arrivalHour, arrivalMinute),
            ClockTime(departureHour, departureMinute));

    private static SimulationTime ClockTime(int hour, int minute) =>
        SimulationTime.FromSeconds((hour * 60 + minute) * 60);
}
