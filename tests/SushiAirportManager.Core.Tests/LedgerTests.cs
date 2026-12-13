using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class LedgerTests
{
    private const double OneTick = 1.0 / 60;
    private const int BurstFlights = 40;
    private const int FlightsPerDay = 90;
    private const int HoursUntilDayOneBegins = 26;

    private static readonly ulong[] _seeds = [1, 2, 3, 4, 5, 6];

    private static List<string> Sorted(IEnumerable<string> lines) => [.. lines.Order(StringComparer.Ordinal)];

    private static Timetable LoneFlight() =>
        Timetable.Create(
            [
                new TimetableSlot(
                    new SlotId(1),
                    new AirlineId(1),
                    AircraftSizeClass.Medium,
                    new GateId(1),
                    SimulationTime.FromSeconds(6 * 3_600),
                    SimulationTime.FromSeconds(7 * 3_600)),
            ],
            SampleAirfields.Prototype()).Value;

    private static Schedule Burst()
    {
        var flights = Enumerable.Range(1, BurstFlights).Select(number => new Flight(
            new FlightId(number),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(number),
            SimulationTime.FromSeconds(6 * 3_600),
            SimulationTime.FromSeconds((6 * 3_600) + (45 * 60))));

        return Schedule.Create(flights, TestAirfields.ManyGates(BurstFlights)).Value;
    }

    private static PlayedDay Play(Schedule schedule, DayRules rules, ulong seed)
    {
        var batch = new DaySimulation(schedule, rules, seed);
        batch.RunToEnd();
        var score = DayScoring.Score(schedule, batch.Outcomes, ScoringRules.Default);
        var live = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);
        TestAirports.RunFor(live, HoursUntilDayOneBegins * 60);

        return new PlayedDay(schedule, batch, score, live);
    }

    private static PlayedDay BusyDay(ulong seed) => Play(TestSchedules.Busy(seed, FlightsPerDay, 3), DayRules.Default, seed);

    private static PlayedDay BurstDay() => Play(Burst(), DayRules.Calm, 1);

    private static void AssertAgrees(PlayedDay played)
    {
        var (schedule, batch, score, live) = played;
        var dayZero = DayZero(live).ToList();
        var flights = schedule.Flights.Count;

        Assert.Equal(flights, dayZero.Count(entry => entry is FlightDeparted or FlightDiverted));
        Assert.Equal(
            Sorted(score.Problems.OfType<LateArrival>().Select(problem => $"{problem.Flight.Value} {problem.Delay.Milliseconds} {TestLedger.Causes(problem.Causes)}")),
            Sorted(dayZero.OfType<ArrivedLate>().Select(late => $"{late.Flight.Value} {late.Delay.Milliseconds} {TestLedger.Causes(late.Causes)}")));
        Assert.Equal(
            Sorted(score.Problems.OfType<LateDeparture>().Select(problem => $"{problem.Flight.Value} {problem.Delay.Milliseconds} {TestLedger.Causes(problem.Causes)}")),
            Sorted(dayZero.OfType<DepartedLate>().Select(late => $"{late.Flight.Value} {late.Delay.Milliseconds} {TestLedger.Causes(late.Causes)}")));
        Assert.Equal(
            Sorted(score.Problems.OfType<Diverted>().Select(problem => $"{problem.Flight.Value} {TestLedger.Causes(problem.Causes)}")),
            Sorted(dayZero.OfType<FlightDiverted>().Select(diverted => $"{diverted.Flight.Value} {TestLedger.Causes(diverted.Causes)}")));
        Assert.Equal(score.DivertedFlights, dayZero.OfType<FlightDiverted>().Count());
        Assert.Equal(flights - score.DivertedFlights, dayZero.OfType<FlightLanded>().Count());
        Assert.Equal(flights - score.DivertedFlights, dayZero.OfType<FlightDeparted>().Count());
        Assert.Equal(batch.Milestones.Count, live.Milestones.Count(milestone => milestone.Flight.Value < 1_000));
    }

    private sealed record PlayedDay(Schedule Schedule, DaySimulation Batch, DayScore Score, AirportSimulation Live);

    private static IEnumerable<LedgerEntry> DayZero(AirportSimulation live) =>
        live.Ledger.Where(entry => entry.Flight.Value < 1_000);

    [Fact]
    public void A_new_airport_has_an_empty_ledger()
    {
        Assert.Empty(TestAirports.Rush().Ledger);
    }

    [Fact]
    public void An_on_time_flight_records_only_its_landing_and_its_takeoff()
    {
        var airport = TestAirports.Live(LoneFlight(), DayRules.Calm, TestAirports.Seed);

        TestAirports.RunFor(airport, 10 * 60);

        Assert.Equal(
            ["21490000 landed 1", "25255000 departed 1"],
            TestLedger.Describe(airport.Ledger));
    }

    [Fact]
    public void An_entry_is_recorded_only_once_the_clock_reaches_it()
    {
        var airport = TestAirports.Live(LoneFlight(), DayRules.Calm, TestAirports.Seed);

        var landing = SimulationTime.FromSeconds(21_490);

        while (airport.Now < landing)
        {
            airport.Advance(OneTick);

            Assert.Equal(airport.Now >= landing, airport.Ledger.Count > 0);
        }

        Assert.Equal(["21490000 landed 1"], TestLedger.Describe(airport.Ledger));
    }

    [Fact]
    public void The_ledger_never_runs_ahead_of_the_clock()
    {
        var airport = TestAirports.Rush(calm: false);

        while (airport.Now < SimulationTime.FromSeconds(14 * 3_600))
        {
            airport.Advance(OneTick);

            Assert.True(airport.Ledger.Count == 0 || airport.Ledger[^1].At <= airport.Now);
        }

        Assert.NotEmpty(airport.Ledger);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    [InlineData(5UL)]
    [InlineData(6UL)]
    public void The_ledger_agrees_with_the_day_score_of_the_same_day(ulong seed)
    {
        AssertAgrees(BusyDay(seed));
    }

    [Fact]
    public void The_ledger_agrees_with_the_day_score_of_a_burst_that_diverts_flights()
    {
        var burst = BurstDay();

        Assert.True(burst.Score.DivertedFlights > 0);
        AssertAgrees(burst);
    }

    [Fact]
    public void Busy_days_and_a_burst_between_them_produce_every_kind_of_entry()
    {
        var entries = _seeds.SelectMany(seed => DayZero(BusyDay(seed).Live)).Concat(DayZero(BurstDay().Live)).ToList();
        Assert.Contains(entries, entry => entry is FlightLanded);
        Assert.Contains(entries, entry => entry is FlightDeparted);
        Assert.Contains(entries, entry => entry is FlightDiverted);
        Assert.Contains(entries, entry => entry is ArrivedLate);
        Assert.Contains(entries, entry => entry is DepartedLate);
    }

    [Fact]
    public void Each_flights_entries_come_in_the_order_the_flight_lives_them()
    {
        var live = BusyDay(2).Live;

        foreach (var flight in DayZero(live).GroupBy(entry => entry.Flight))
        {
            var kinds = flight.Select(entry => entry switch
            {
                FlightLanded => 0,
                ArrivedLate => 1,
                DepartedLate => 2,
                FlightDeparted => 3,
                FlightDiverted => 4,
                _ => throw new ArgumentOutOfRangeException(nameof(entry), entry, "Unknown ledger entry."),
            }).ToList();

            Assert.Equal(kinds.Order().ToList(), kinds);
            Assert.Equal(kinds.Distinct().Count(), kinds.Count);
            Assert.Equal(flight.Select(entry => entry.At).Order().ToList(), flight.Select(entry => entry.At).ToList());
        }
    }

    [Fact]
    public void The_ledger_is_in_the_order_things_happened()
    {
        var live = BusyDay(3).Live;

        Assert.Equal(live.Ledger.Select(entry => entry.At).Order().ToList(), live.Ledger.Select(entry => entry.At).ToList());
    }

    [Fact]
    public void A_diverted_flight_earns_no_landing_or_departure_entry()
    {
        var live = BurstDay().Live;
        var diverted = DayZero(live).OfType<FlightDiverted>().Select(entry => entry.Flight).ToList();

        Assert.NotEmpty(diverted);
        Assert.All(diverted, flight => Assert.DoesNotContain(live.Ledger, entry => entry.Flight == flight && entry is FlightLanded or FlightDeparted));
    }

    [Fact]
    public void The_same_seed_and_frames_give_the_same_ledger()
    {
        var first = BusyDay(2).Live;
        var second = BusyDay(2).Live;

        Assert.Equal(TestLedger.Describe(first.Ledger), TestLedger.Describe(second.Ledger));
    }

    [Fact]
    public void Slicing_the_frames_differently_gives_the_same_ledger()
    {
        var schedule = TestSchedules.Busy(2, FlightsPerDay, 3);
        var whole = TestAirports.Live(TestAirports.TimetableOf(schedule), DayRules.Default, 2);
        var halves = TestAirports.Live(TestAirports.TimetableOf(schedule), DayRules.Default, 2);

        TestAirports.RunFor(whole, 10 * 60);
        TestAirports.RunFor(halves, 10 * 60 * 2, frameSeconds: 0.5);

        Assert.Equal(TestLedger.Describe(whole.Ledger), TestLedger.Describe(halves.Ledger));
    }

    [Fact]
    public void A_removed_slot_leaves_no_entries_in_the_ledger_after_the_edit()
    {
        var unedited = TestAirports.Rush(calm: false);
        var edited = TestAirports.Rush(calm: false);

        TestAirports.RunFor(unedited, 9 * 60);
        TestAirports.RunFor(edited, 9 * 60);
        edited.Submit(new ReplaceTimetable(edited.Timetable.WithoutSlot(new SlotId(12))));
        TestAirports.RunFor(unedited, 3 * 60);
        TestAirports.RunFor(edited, 3 * 60);

        Assert.Contains(unedited.Ledger, entry => entry.Flight == new FlightId(12));
        Assert.DoesNotContain(edited.Ledger, entry => entry.Flight == new FlightId(12));
    }

    [Fact]
    public void The_entries_before_an_edit_are_the_same_with_and_without_it()
    {
        var unedited = TestAirports.Rush(calm: false);
        var edited = TestAirports.Rush(calm: false);

        TestAirports.RunFor(unedited, 9 * 60);
        TestAirports.RunFor(edited, 9 * 60);
        var before = TestLedger.Describe(edited.Ledger);
        edited.Submit(new ReplaceTimetable(edited.Timetable.WithoutSlot(new SlotId(12))));
        edited.Advance(1.0);

        Assert.Equal(TestLedger.Describe(unedited.Ledger), before);
        Assert.Equal(before, TestLedger.Describe(edited.Ledger.Take(before.Count)));
    }

    [Fact]
    public void Every_entry_is_a_sealed_record_that_holds_no_delegates()
    {
        var entryTypes = typeof(LedgerEntry).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false } && type.IsAssignableTo(typeof(LedgerEntry)))
            .ToList();

        Assert.NotEmpty(entryTypes);
        Assert.All(entryTypes, type => Assert.True(type.IsSealed));
        Assert.All(entryTypes, type => Assert.NotNull(type.GetMethod("<Clone>$")));
        Assert.All(
            entryTypes,
            type => Assert.DoesNotContain(type.GetProperties(), property => property.PropertyType.IsAssignableTo(typeof(Delegate))));
    }
}
