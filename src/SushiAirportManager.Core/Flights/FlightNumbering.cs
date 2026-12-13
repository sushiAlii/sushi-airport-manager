using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Flights;

public static class FlightNumbering
{
    private const int SlotsPerDay = 1_000;

    public const int LastSlot = SlotsPerDay - 1;

    public static bool IsValid(SlotId slot) => slot.Value is >= 1 and <= LastSlot;

    public static FlightId For(SimulationDay day, SlotId slot) => new((day.Value * SlotsPerDay) + slot.Value);

    public static SlotId SlotOf(FlightId flight) => new(flight.Value % SlotsPerDay);

    public static SimulationDay DayOf(FlightId flight) => new(flight.Value / SlotsPerDay);
}
