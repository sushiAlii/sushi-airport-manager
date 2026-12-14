using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal static class TestAirports
{
    public const ulong Seed = 5;

    public static FinanceRules Sandbox { get; } = FinanceRules.NewCeo with
    {
        StartingFunds = Money.FromUnits(1_000_000_000),
        Reputation = FinanceRules.NewCeo.Reputation with { FeeCutBasisPoints = 0, FeeBonusBasisPoints = 0 },
    };

    public static AirportSimulation Rush(bool calm = true, SimulationTime? startAt = null, FinanceRules? finance = null) =>
        new(
            SampleTimetables.MorningRush(),
            calm ? DayRules.Calm : DayRules.Default,
            ScoringRules.Default,
            finance ?? Sandbox,
            Seed,
            startAt ?? SimulationTime.Zero);

    public static AirportSimulation Live(Timetable timetable, DayRules rules, ulong seed, FinanceRules? finance = null) =>
        new(timetable, rules, ScoringRules.Default, finance ?? Sandbox, seed, SimulationTime.Zero);

    public static Timetable EmptyTimetable() => Timetable.Create([], SampleTimetables.MorningRush().Airfield).Value;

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
