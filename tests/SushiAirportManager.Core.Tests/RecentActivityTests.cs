using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class RecentActivityTests
{
    private const int HoursUntilDayOneBegins = 26;
    private const int BurstFlights = 40;
    private const int FlightsPerDay = 90;

    private static readonly SimulationTime _day = SimulationTime.FromSeconds(24 * 3_600);
    private static readonly SimulationTime _fortyEightHours = SimulationTime.FromSeconds(48 * 3_600);
    private static readonly ulong[] _seeds = [1, 2, 3, 4, 5, 6];
    private static readonly ScoringRules _rules = ScoringRules.Default;

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static FlightLanded Landed(int flight, double hour, AircraftSizeClass size = AircraftSizeClass.Medium) =>
        new(new FlightId(flight), Hours(hour), size);

    private static FlightDeparted Departed(int flight, double hour, AircraftSizeClass size = AircraftSizeClass.Medium) =>
        new(new FlightId(flight), Hours(hour), size);

    private static ArrivedLate ArrivedLate(int flight, double hour) =>
        new(new FlightId(flight), Hours(hour), SimulationTime.FromSeconds(20 * 60), []);

    private static DepartedLate DepartedLate(int flight, double hour) =>
        new(new FlightId(flight), Hours(hour), SimulationTime.FromSeconds(20 * 60), []);

    private static FlightDiverted Diverted(int flight, double hour) =>
        new(new FlightId(flight), Hours(hour), AircraftSizeClass.Medium, []);

    private static (DayScore Score, List<LedgerEntry> DayZero, SimulationTime End) PlayedDay(Schedule schedule, DayRules rules, ulong seed)
    {
        var batch = new DaySimulation(schedule, rules, seed);
        batch.RunToEnd();
        var live = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);
        TestAirports.RunFor(live, HoursUntilDayOneBegins * 60);

        return (
            DayScoring.Score(schedule, batch.Outcomes, _rules),
            [.. live.Ledger.Where(entry => entry.Flight.Value < 1_000)],
            live.Now);
    }

    private static void AssertMatches(DayScore score, ActivitySummary summary)
    {
        Assert.Equal(score.ArrivalsOnTime, summary.ArrivalsOnTime);
        Assert.Equal(score.DeparturesOnTime, summary.DeparturesOnTime);
        Assert.Equal(score.FlightCount, summary.Arrivals);
        Assert.Equal(score.FlightCount, summary.Departures);
        Assert.Equal(score.DivertedFlights, summary.Diverted);
        Assert.Equal(score.LandingRevenue, summary.LandingRevenue);
        Assert.Equal(score.PassengerRevenue, summary.PassengerRevenue);
        Assert.Equal(score.Revenue, summary.Revenue);
        Assert.Equal(score.ArrivalOnTimeRate, summary.ArrivalOnTimeRate);
        Assert.Equal(score.DepartureOnTimeRate, summary.DepartureOnTimeRate);
    }

    [Fact]
    public void An_empty_ledger_has_no_revenue_and_perfect_rates()
    {
        var summary = RecentActivity.Over([], Hours(10), _day, _rules);

        Assert.Equal(Money.Zero, summary.Revenue);
        Assert.Equal(0, summary.Diverted);
        Assert.Equal(1.0, summary.ArrivalOnTimeRate);
        Assert.Equal(1.0, summary.DepartureOnTimeRate);
    }

    [Fact]
    public void An_entry_exactly_one_window_old_is_outside_it_and_one_made_now_is_inside()
    {
        var ledger = new LedgerEntry[] { Landed(1, 10), Landed(2, 34), Landed(3, 35) };

        var summary = RecentActivity.Over(ledger, Hours(34), _day, _rules);

        Assert.Equal(1, summary.Arrivals);
    }

    [Fact]
    public void An_entry_after_now_is_not_counted()
    {
        var ledger = new LedgerEntry[] { Landed(1, 10), Landed(2, 10.5) };

        var summary = RecentActivity.Over(ledger, Hours(10), _day, _rules);

        Assert.Equal(1, summary.Arrivals);
    }

    [Fact]
    public void Revenue_is_the_landing_fee_at_landing_and_the_passenger_fee_at_takeoff()
    {
        var ledger = new LedgerEntry[]
        {
            Landed(1, 6, AircraftSizeClass.Heavy),
            Landed(2, 7, AircraftSizeClass.Light),
            Departed(1, 8, AircraftSizeClass.Heavy),
        };

        var summary = RecentActivity.Over(ledger, Hours(9), _day, _rules);

        var fees = _rules.Fees;
        Assert.Equal(
            fees.LandingFeeFor(AircraftSizeClass.Heavy).Plus(fees.LandingFeeFor(AircraftSizeClass.Light)),
            summary.LandingRevenue);
        Assert.Equal(fees.PassengerRevenueFor(AircraftSizeClass.Heavy), summary.PassengerRevenue);
    }

    [Fact]
    public void A_diverted_flight_earns_nothing_and_counts_against_both_rates()
    {
        var ledger = new LedgerEntry[] { Landed(1, 6), Departed(1, 7), Diverted(2, 8) };

        var summary = RecentActivity.Over(ledger, Hours(9), _day, _rules);

        Assert.Equal(1, summary.Diverted);
        Assert.Equal(2, summary.Arrivals);
        Assert.Equal(2, summary.Departures);
        Assert.Equal(0.5, summary.ArrivalOnTimeRate);
        Assert.Equal(0.5, summary.DepartureOnTimeRate);
    }

    [Fact]
    public void Late_arrivals_and_departures_lower_their_own_rate_only()
    {
        var ledger = new LedgerEntry[]
        {
            Landed(1, 6), Landed(2, 6), Landed(3, 6), Landed(4, 6),
            ArrivedLate(1, 6.1),
            DepartedLate(2, 6.9),
            Departed(1, 7), Departed(2, 7), Departed(3, 7), Departed(4, 7),
        };

        var summary = RecentActivity.Over(ledger, Hours(9), _day, _rules);

        Assert.Equal(0.75, summary.ArrivalOnTimeRate);
        Assert.Equal(0.75, summary.DepartureOnTimeRate);
    }

    [Fact]
    public void A_late_arrival_whose_landing_fell_before_the_window_never_makes_a_rate_negative()
    {
        var ledger = new LedgerEntry[] { Landed(1, 9.99), ArrivedLate(1, 10.05) };

        var summary = RecentActivity.Over(ledger, Hours(10.1), SimulationTime.FromSeconds(5 * 60), _rules);

        Assert.InRange(summary.ArrivalOnTimeRate, 0.0, 1.0);
        Assert.True(summary.ArrivalsOnTime >= 0);
    }

    [Fact]
    public void The_live_ledger_is_in_time_order_which_the_backwards_scan_relies_on()
    {
        var ledgers = _seeds
            .Select(seed => LiveLedgerOf(TestSchedules.Busy(seed, FlightsPerDay, 3), DayRules.Default, seed))
            .Append(LiveLedgerOf(TestSchedules.Burst(BurstFlights), DayRules.Calm, 1));

        foreach (var ledger in ledgers)
        {
            Assert.NotEmpty(ledger);
            Assert.Equal(ledger.Select(entry => entry.At).Order().ToList(), ledger.Select(entry => entry.At).ToList());
        }
    }

    private static IReadOnlyList<LedgerEntry> LiveLedgerOf(Schedule schedule, DayRules rules, ulong seed)
    {
        var live = TestAirports.Live(TestAirports.TimetableOf(schedule), rules, seed);
        TestAirports.RunFor(live, HoursUntilDayOneBegins * 60);

        return live.Ledger;
    }

    [Fact]
    public void Over_a_whole_day_it_agrees_with_day_scoring_on_busy_days()
    {
        foreach (var seed in _seeds)
        {
            var (score, dayZero, end) = PlayedDay(TestSchedules.Busy(seed, FlightsPerDay, 3), DayRules.Default, seed);

            AssertMatches(score, RecentActivity.Over(dayZero, end, _fortyEightHours, _rules));
        }
    }

    [Fact]
    public void Over_a_whole_day_it_agrees_with_day_scoring_on_a_day_with_diversions()
    {
        var (score, dayZero, end) = PlayedDay(TestSchedules.Burst(BurstFlights), DayRules.Calm, 1);

        Assert.True(score.DivertedFlights > 0);
        AssertMatches(score, RecentActivity.Over(dayZero, end, _fortyEightHours, _rules));
    }
}
