using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal static class TestAirports
{
    public const ulong Seed = 5;

    public static AirportSimulation Rush(bool calm = true, SimulationTime? startAt = null) =>
        new(SampleTimetables.MorningRush(), calm ? DayRules.Calm : DayRules.Default, ScoringRules.Default, Seed, startAt ?? SimulationTime.Zero);

    public static AirportSimulation Live(Timetable timetable, DayRules rules, ulong seed) =>
        new(timetable, rules, ScoringRules.Default, seed, SimulationTime.Zero);

    public static Timetable TimetableOf(Schedule schedule) =>
        Timetable.Create(
            schedule.Flights.Select(flight => new TimetableSlot(
                new SlotId(flight.Id.Value),
                flight.Airline,
                flight.Size,
                flight.Gate,
                flight.Arrival,
                flight.Departure)),
            schedule.Airfield).Value;

    public static void RunFor(AirportSimulation airport, int frames, double frameSeconds = 1.0)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            airport.Advance(frameSeconds);
        }
    }
}
