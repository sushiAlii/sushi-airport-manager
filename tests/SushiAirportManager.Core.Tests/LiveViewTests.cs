using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class LiveViewTests
{
    private const double OneTick = 1.0 / 60;
    private const double FourMinutes = 4.0;
    private const int HoursUntilDayOneBegins = 26;

    private static readonly ulong[] _seeds = [1, 2, 3];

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

    private static Schedule Burst() =>
        Schedule.Create(
            Enumerable.Range(1, 40).Select(number => new Flight(
                new FlightId(number),
                new AirlineId(1),
                AircraftSizeClass.Medium,
                new GateId(number),
                SimulationTime.FromSeconds(6 * 3_600),
                SimulationTime.FromSeconds((6 * 3_600) + (45 * 60)))),
            TestAirfields.ManyGates(40)).Value;

    private static IEnumerable<(Schedule Schedule, DayRules Rules, ulong Seed)> Days()
    {
        foreach (var seed in _seeds)
        {
            yield return (TestSchedules.Busy(seed, 90, 3), DayRules.Default, seed);
        }

        yield return (Burst(), DayRules.Calm, 1);
        yield return (SampleSchedules.MorningRush(), DayRules.Default, TestAirports.Seed);
    }

    private static DayReplay ReplayOf(Schedule schedule, DayRules rules, ulong seed)
    {
        var batch = new DaySimulation(schedule, rules, seed);
        batch.RunToEnd();

        return DayReplay.From(schedule, batch.Outcomes, batch.RunwayMovements);
    }

    private static List<Placement> PlacementsOfTheOnlyFlight(AirportSimulation airport, int untilSeconds)
    {
        var placements = new List<Placement>();

        while (airport.Now < SimulationTime.FromSeconds(untilSeconds))
        {
            airport.Advance(OneTick);

            if (airport.View().Markers.SingleOrDefault() is { } marker && (placements.Count == 0 || placements[^1] != marker.Placement))
            {
                placements.Add(marker.Placement);
            }
        }

        return placements;
    }

    [Fact]
    public void A_new_airport_shows_nothing()
    {
        var view = TestAirports.Rush().View();

        Assert.Empty(view.Markers);
        Assert.Equal(new QueueCounts(0, 0, 0, 0), view.Queues);
        Assert.Equal(SimulationTime.Zero, view.Time);
    }

    [Fact]
    public void The_view_carries_the_time_of_the_airport()
    {
        var airport = TestAirports.Rush();

        airport.Advance(1.0);

        Assert.Equal(airport.Now, airport.View().Time);
    }

    [Fact]
    public void A_lone_flight_is_not_shown_before_its_approach_begins()
    {
        var airport = TestAirports.Live(LoneFlight(), DayRules.Calm, TestAirports.Seed);

        while (airport.Now < SimulationTime.FromSeconds(21_480))
        {
            airport.Advance(OneTick);

            Assert.Empty(airport.View().Markers);
        }
    }

    [Fact]
    public void A_lone_flight_moves_through_every_stage_of_its_visit_in_order_without_waiting()
    {
        var airport = TestAirports.Live(LoneFlight(), DayRules.Calm, TestAirports.Seed);

        var placements = PlacementsOfTheOnlyFlight(airport, 26_000);

        Assert.Equal(
            [Placement.Landing, Placement.Taxiing, Placement.AtGate, Placement.Taxiing, Placement.TakingOff],
            placements);
    }

    [Fact]
    public void A_flight_leaves_the_view_once_its_takeoff_roll_is_done()
    {
        var airport = TestAirports.Live(LoneFlight(), DayRules.Calm, TestAirports.Seed);

        TestAirports.RunFor(airport, 8 * 60);

        Assert.Empty(airport.View().Markers);
    }

    [Fact]
    public void A_flight_at_its_gate_sits_on_the_stand_and_is_on_time_when_nothing_delayed_it()
    {
        var airport = TestAirports.Live(LoneFlight(), DayRules.Calm, TestAirports.Seed);

        while (airport.Now < SimulationTime.FromSeconds(23_000))
        {
            airport.Advance(OneTick);
        }

        var marker = Assert.Single(airport.View().Markers);
        Assert.Equal(Placement.AtGate, marker.Placement);
        Assert.Equal(SimulationTime.Zero, marker.Behind);
        Assert.Equal(0, marker.Position.Fraction);
        Assert.Equal(new FlightId(1), marker.Flight);
        Assert.Equal(1, airport.View().Queues.AtGates);
    }

    [Fact]
    public void The_view_agrees_with_the_replay_of_the_same_finished_day_at_every_sampled_time()
    {
        foreach (var (schedule, rules, seed) in Days())
        {
            var replay = ReplayOf(schedule, rules, seed);
            var airport = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);

            while (airport.Now < SimulationTime.FromSeconds(HoursUntilDayOneBegins * 3_600))
            {
                airport.Advance(FourMinutes);

                var live = airport.View();
                var expected = replay.At(airport.Now);

                Assert.Equal(Describe(expected.Markers), Describe(live.Markers));
                Assert.Equal(expected.Queues, live.Queues);
                Assert.Equal(airport.Now, live.Time);
            }
        }
    }

    [Fact]
    public void Queue_positions_in_the_air_and_for_takeoff_match_the_replay()
    {
        var seen = new HashSet<Placement>();

        foreach (var (schedule, rules, seed) in Days())
        {
            var replay = ReplayOf(schedule, rules, seed);
            var airport = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);

            while (airport.Now < SimulationTime.FromSeconds(HoursUntilDayOneBegins * 3_600))
            {
                airport.Advance(FourMinutes);

                var expected = replay.At(airport.Now).Markers.Where(IsOrderedByTheRunway).ToDictionary(marker => marker.Flight);
                var actual = airport.View().Markers.Where(IsOrderedByTheRunway).ToList();

                Assert.Equal(expected.Count, actual.Count);
                Assert.All(actual, marker => Assert.Equal(expected[marker.Flight].QueuePosition, marker.QueuePosition));
                seen.UnionWith(actual.Where(marker => marker.QueuePosition > 0).Select(marker => marker.Placement));
            }
        }

        Assert.Contains(Placement.Airborne, seen);
    }

    [Fact]
    public void Flights_waiting_for_a_gate_are_numbered_without_gaps_per_stand()
    {
        var waiting = new List<FlightMarker>();

        foreach (var (schedule, rules, seed) in Days())
        {
            var airport = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);

            while (airport.Now < SimulationTime.FromSeconds(HoursUntilDayOneBegins * 3_600))
            {
                airport.Advance(FourMinutes);

                var atStands = airport.View().Markers
                    .Where(marker => marker.Placement == Placement.WaitingAtStand)
                    .GroupBy(marker => marker.Position.From);

                foreach (var stand in atStands)
                {
                    Assert.Equal(Enumerable.Range(0, stand.Count()).ToList(), stand.Select(marker => marker.QueuePosition).Order().ToList());
                    waiting.AddRange(stand);
                }
            }
        }

        Assert.NotEmpty(waiting);
    }

    [Fact]
    public void Every_flight_has_left_the_view_when_the_day_is_over()
    {
        foreach (var (schedule, rules, seed) in Days())
        {
            var airport = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);

            TestAirports.RunFor(airport, HoursUntilDayOneBegins * 60);

            Assert.Empty(airport.View().Markers);
        }
    }

    [Fact]
    public void The_same_seed_and_frames_give_the_same_view()
    {
        var schedule = TestSchedules.Busy(2, 90, 3);
        var first = TestAirports.Live(TestAirports.TimetableOf(schedule), DayRules.Default, 2);
        var second = TestAirports.Live(TestAirports.TimetableOf(schedule), DayRules.Default, 2);

        for (var frame = 0; frame < 30; frame++)
        {
            first.Advance(FourMinutes);
            second.Advance(FourMinutes);

            Assert.Equal(first.View().Markers, second.View().Markers);
        }
    }

    [Fact]
    public void A_flight_removed_from_the_timetable_never_shows_in_the_view()
    {
        var airport = TestAirports.Rush();

        TestAirports.RunFor(airport, 9 * 60);
        airport.Submit(new ReplaceTimetable(airport.Timetable.WithoutSlot(new SlotId(12))));

        while (airport.Now < SimulationTime.FromSeconds(13 * 3_600))
        {
            airport.Advance(FourMinutes);

            Assert.DoesNotContain(airport.View().Markers, marker => marker.Flight == new FlightId(12));
        }
    }

    private static bool IsOrderedByTheRunway(FlightMarker marker) =>
        marker.Placement is Placement.Airborne or Placement.QueuedForTakeoff;

    private static List<string> Describe(IEnumerable<FlightMarker> markers) =>
        [
            .. markers
                .OrderBy(marker => marker.Flight.Value)
                .Select(marker => string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"{marker.Flight.Value} {marker.Placement} {marker.Position.From.Value}>{marker.Position.To.Value}@{marker.Position.Fraction:R} {marker.Runway?.Value} {marker.Behind.Milliseconds}")),
        ];
}
