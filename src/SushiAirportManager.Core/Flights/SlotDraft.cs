using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public sealed record SlotDraft(
    SlotId Id,
    AirlineId Airline,
    AircraftSizeClass Size,
    GateId Gate,
    string Arrival,
    string Departure)
{
    public static SlotDraft Of(TimetableSlot slot) => new(
        slot.Id,
        slot.Airline,
        slot.Size,
        slot.Gate,
        ClockTimes.Format(slot.Arrival),
        ClockTimes.Format(slot.Departure));
}
