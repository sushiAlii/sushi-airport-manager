using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ProblemFeedTests
{
    private static readonly SimulationTime _twentyMinutes = SimulationTime.FromSeconds(20 * 60);
    private static readonly ScoringRules _rules = ScoringRules.Default;

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static SimulationTime DayTwo(int hours, int minutes) =>
        new SimulationDay(1).At(SimulationTime.FromSeconds((hours * 3_600) + (minutes * 60)));

    private static FlightLanded Landed(int flight, double hour) => new(new FlightId(flight), Hours(hour), AircraftSizeClass.Medium);

    private static FlightDeparted Departed(int flight, double hour) => new(new FlightId(flight), Hours(hour), AircraftSizeClass.Medium);

    private static ArrivedLate ArrivedLate(int flight, double hour) => new(new FlightId(flight), Hours(hour), _twentyMinutes, []);

    private static DepartedLate DepartedLate(int flight, double hour) => new(new FlightId(flight), Hours(hour), _twentyMinutes, []);

    private static FlightDiverted Diverted(int flight, double hour) => new(new FlightId(flight), Hours(hour), AircraftSizeClass.Medium, []);

    [Fact]
    public void An_empty_ledger_has_an_empty_feed()
    {
        Assert.Empty(ProblemFeed.Latest([], 5));
    }

    [Fact]
    public void Only_late_and_diverted_entries_are_problems()
    {
        var ledger = new LedgerEntry[]
        {
            Landed(1, 6), ArrivedLate(1, 6.1), Departed(1, 7), DepartedLate(2, 7.1), Diverted(3, 7.2),
        };

        var feed = ProblemFeed.Latest(ledger, 10);

        Assert.Equal([typeof(FlightDiverted), typeof(DepartedLate), typeof(ArrivedLate)], feed.Select(entry => entry.GetType()));
    }

    [Fact]
    public void The_newest_problems_come_first_and_the_count_is_a_limit()
    {
        var ledger = new LedgerEntry[] { ArrivedLate(1, 6), ArrivedLate(2, 7), ArrivedLate(3, 8), ArrivedLate(4, 9) };

        var feed = ProblemFeed.Latest(ledger, 2);

        Assert.Equal([4, 3], feed.Select(entry => entry.Flight.Value));
    }

    [Fact]
    public void Asking_for_everything_with_an_enormous_count_returns_just_the_problems_there_are()
    {
        var feed = ProblemFeed.Latest([ArrivedLate(1, 6), Landed(2, 7)], int.MaxValue);

        Assert.Equal([1], feed.Select(entry => entry.Flight.Value));
    }

    [Fact]
    public void A_count_of_zero_gives_an_empty_feed_and_a_negative_count_is_refused()
    {
        Assert.Empty(ProblemFeed.Latest([ArrivedLate(1, 6)], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProblemFeed.Latest([], -1));
    }

    [Fact]
    public void A_late_arrival_reads_like_the_day_score_problem_with_the_time_in_front()
    {
        var entry = new ArrivedLate(
            new FlightId(1003),
            DayTwo(6, 42),
            SimulationTime.FromSeconds(22 * 60),
            [new DelaySegment(DelayCause.RunwayQueue, _twentyMinutes)]);

        Assert.Equal("Day 2 06:42  Flight 1003 arrived 22 min late: runway queue", LedgerEntryText.Describe(entry, _rules));
    }

    [Fact]
    public void A_late_departure_names_its_main_cause()
    {
        var entry = new DepartedLate(
            new FlightId(7),
            DayTwo(8, 5),
            _twentyMinutes,
            [new DelaySegment(DelayCause.GateWait, SimulationTime.FromSeconds(5 * 60)), new DelaySegment(DelayCause.TurnaroundOverrun, SimulationTime.FromSeconds(15 * 60))]);

        Assert.Equal("Day 2 08:05  Flight 7 left 20 min late: slow turnaround", LedgerEntryText.Describe(entry, _rules));
    }

    [Fact]
    public void A_diversion_says_how_much_it_cost()
    {
        var entry = new FlightDiverted(new FlightId(5), DayTwo(7, 0), AircraftSizeClass.Medium, [new DelaySegment(DelayCause.AirborneHolding, _twentyMinutes)]);

        Assert.Equal("Day 2 07:00  Flight 5 diverted, $2,528 lost: airborne holding", LedgerEntryText.Describe(entry, _rules));
    }

    [Fact]
    public void A_diversion_without_a_recorded_cause_still_reads_cleanly()
    {
        var entry = new FlightDiverted(new FlightId(5), DayTwo(7, 0), AircraftSizeClass.Light, []);

        Assert.Equal("Day 2 07:00  Flight 5 diverted, $392 lost", LedgerEntryText.Describe(entry, _rules));
    }

    [Fact]
    public void Landings_and_takeoffs_have_text_too()
    {
        Assert.Equal("Day 1 06:00  Flight 4 landed", LedgerEntryText.Describe(Landed(4, 6), _rules));
        Assert.Equal("Day 1 07:30  Flight 4 took off", LedgerEntryText.Describe(Departed(4, 7.5), _rules));
    }
}
