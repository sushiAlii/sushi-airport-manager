using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public sealed record TimetableSlot(
    SlotId Id,
    AirlineId Airline,
    AircraftSizeClass Size,
    GateId Gate,
    SimulationTime Arrival,
    SimulationTime Departure)
{
    public Flight FlightOn(SimulationDay day) =>
        new(FlightNumbering.For(day, Id), Airline, Size, Gate, day.At(Arrival), day.At(Departure));
}
