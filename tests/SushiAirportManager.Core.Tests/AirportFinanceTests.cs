using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirportFinanceTests
{
    private const int FramesPerHour = 60;
    private const int BurstFlights = 40;

    private static readonly FinanceRules _rules = TestAirports.Sandbox;

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static void RunHours(AirportSimulation airport, int hours) => TestAirports.RunFor(airport, hours * FramesPerHour);

    private static Money Hourly(AirportSimulation airport) => _rules.Costs.HourlyFor(airport.Timetable.Airfield);

    private static AirportSimulation Empty(FinanceRules? finance = null, SimulationTime? startAt = null) =>
        new(
            TestAirports.EmptyTimetable(),
            DayRules.Calm,
            ScoringRules.Default,
            finance ?? _rules,
            TestAirports.Seed,
            startAt ?? SimulationTime.Zero);

    private static AirportSimulation Broke() =>
        Empty(_rules with { StartingFunds = Money.FromUnits(1_000) });

    private static AircraftSizeClass SizeOf(LedgerEntry entry) =>
        entry switch
        {
            FlightLanded landed => landed.Size,
            FlightDeparted departed => departed.Size,
            _ => throw new ArgumentOutOfRangeException(nameof(entry), entry, null),
        };

    [Fact]
    public void A_new_airport_holds_the_starting_funds_and_has_made_no_transactions()
    {
        var airport = TestAirports.Rush();

        Assert.Equal(_rules.StartingFunds, airport.Cash().Balance);
        Assert.Empty(airport.Transactions);
    }

    [Fact]
    public void An_empty_airport_pays_its_running_cost_at_each_hour_boundary_and_earns_nothing()
    {
        var airport = Empty();

        RunHours(airport, 24);

        var costs = airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.RunningCost).ToList();

        Assert.Equal(24, airport.Transactions.Count);
        Assert.Equal(Enumerable.Range(1, 24).Select(hour => Hours(hour)), costs.Select(cost => cost.At));
        Assert.All(costs, cost => Assert.Equal(Hourly(airport).Negated(), cost.Amount));
        Assert.Equal(_rules.StartingFunds.Minus(Hourly(airport).Times(24)), airport.Cash().Balance);
    }

    [Fact]
    public void Starting_between_hours_charges_nothing_for_the_hour_already_under_way()
    {
        var airport = Empty(startAt: Hours(5.5));

        Assert.Empty(airport.Transactions);

        RunHours(airport, 1);

        Assert.Single(airport.Transactions);
        Assert.Equal(Hours(6), airport.Transactions[0].At);
    }

    [Fact]
    public void Running_cost_depends_on_the_airfield_and_not_on_the_flights()
    {
        var quiet = Empty();
        var busy = TestAirports.Rush();

        RunHours(quiet, 3);
        RunHours(busy, 3);

        var quietCosts = quiet.Transactions.Where(transaction => transaction.Kind == TransactionKind.RunningCost).ToList();
        var busyCosts = busy.Transactions.Where(transaction => transaction.Kind == TransactionKind.RunningCost).ToList();

        Assert.Equal(quietCosts, busyCosts);
    }

    [Fact]
    public void Fees_and_movement_costs_follow_the_ledger_and_match_the_rolling_revenue_rule()
    {
        var airport = TestAirports.Rush(calm: false);

        RunHours(airport, 48);

        var cash = CashFlow.Over(airport.Transactions, airport.Now, airport.Now);
        var activity = RecentActivity.Over(airport.Ledger, airport.Now, airport.Now, ScoringRules.Default);

        Assert.True(cash.Income > Money.Zero);
        Assert.Equal(activity.Revenue, cash.Income);
    }

    [Fact]
    public void A_landing_earns_the_landing_fee_and_a_departure_earns_the_passenger_fees()
    {
        var airport = TestAirports.Rush();

        RunHours(airport, 24);

        var fees = ScoringRules.Default.Fees;
        var landings = airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.LandingFee).ToList();
        var departures = airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.PassengerFees).ToList();

        Assert.Equal(
            airport.Ledger.OfType<FlightLanded>().Select(landed => (landed.Flight, landed.At, fees.LandingFeeFor(landed.Size))),
            landings.Select(landing => (landing.Flight!.Value, landing.At, landing.Amount)));
        Assert.Equal(
            airport.Ledger.OfType<FlightDeparted>().Select(departed => (departed.Flight, departed.At, fees.PassengerRevenueFor(departed.Size))),
            departures.Select(departure => (departure.Flight!.Value, departure.At, departure.Amount)));
    }

    [Fact]
    public void A_movement_costs_money_at_landing_and_at_takeoff_and_nowhere_else()
    {
        var airport = TestAirports.Rush();

        RunHours(airport, 24);

        var expected = airport.Ledger.Where(entry => entry is FlightLanded or FlightDeparted).ToList();
        var movements = airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.MovementCost).ToList();

        Assert.NotEmpty(expected);
        Assert.Equal(
            expected.Select(entry => (entry.Flight, entry.At, _rules.Costs.PerMovementFor(SizeOf(entry)).Negated())),
            movements.Select(movement => (movement.Flight!.Value, movement.At, movement.Amount)));
    }

    [Fact]
    public void A_diverted_flight_earns_nothing_and_costs_nothing()
    {
        var airport = TestAirports.Live(TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights)), DayRules.Calm, 1);

        RunHours(airport, 36);

        var diverted = airport.Ledger.OfType<FlightDiverted>().Select(entry => entry.Flight).ToList();

        Assert.NotEmpty(diverted);
        Assert.All(diverted, flight => Assert.DoesNotContain(airport.Transactions, transaction => transaction.Flight == flight));
    }

    [Fact]
    public void The_balance_is_the_starting_funds_plus_every_transaction()
    {
        var airport = TestAirports.Rush(calm: false);

        RunHours(airport, 72);

        Assert.Equal(
            _rules.StartingFunds.Plus(Money.Sum(airport.Transactions.Select(transaction => transaction.Amount))),
            airport.Cash().Balance);
    }

    [Fact]
    public void Transactions_are_recorded_in_time_order()
    {
        var airport = TestAirports.Rush(calm: false);

        RunHours(airport, 72);

        var times = airport.Transactions.Select(transaction => transaction.At).ToList();

        Assert.Equal(times.Order(), times);
    }

    [Fact]
    public void The_same_seed_gives_the_same_transactions_and_another_seed_gives_different_ones()
    {
        var timetable = SampleTimetables.MorningRush();
        var first = TestAirports.Live(timetable, DayRules.Default, 7);
        var again = TestAirports.Live(timetable, DayRules.Default, 7);
        var other = TestAirports.Live(timetable, DayRules.Default, 8);

        RunHours(first, 48);
        RunHours(again, 48);
        RunHours(other, 48);

        Assert.Equal(first.Transactions, again.Transactions);
        Assert.NotEqual(first.Transactions, other.Transactions);
    }

    [Fact]
    public void Midnight_settlement_counts_a_negative_balance_toward_bankruptcy()
    {
        var airport = Broke();

        RunHours(airport, 23);
        Assert.Equal(0, airport.Cash().DeficitDays);

        RunHours(airport, 1);
        Assert.Equal(1, airport.Cash().DeficitDays);

        RunHours(airport, 24);
        Assert.Equal(2, airport.Cash().DeficitDays);
        Assert.False(airport.Cash().IsBankrupt);
    }

    [Fact]
    public void The_third_negative_midnight_in_a_row_bankrupts_the_airport_and_stops_time()
    {
        var airport = Broke();

        RunHours(airport, 72);

        Assert.True(airport.Cash().IsBankrupt);
        Assert.Equal(Hours(72), airport.Now);

        var transactions = airport.Transactions.Count;
        var tick = airport.Tick;

        var batch = airport.Advance(60);

        Assert.Equal(0, batch.Ticks);
        Assert.Equal(Hours(72), airport.Now);
        Assert.Equal(tick, airport.Tick);
        Assert.Equal(transactions, airport.Transactions.Count);
    }

    [Fact]
    public void A_frame_that_goes_bankrupt_part_way_stops_on_that_tick()
    {
        var airport = Broke();

        TestAirports.RunFor(airport, (72 * FramesPerHour) - 1);
        airport.Speed = GameSpeed.Fastest;

        airport.Advance(1.0);

        Assert.True(airport.Cash().IsBankrupt);
        Assert.Equal(Hours(72), airport.Now);
    }

    [Fact]
    public void A_positive_midnight_resets_the_deficit_count()
    {
        var airport = TestAirports.Rush(finance: _rules with { StartingFunds = Money.FromUnits(20_000) });

        RunHours(airport, 24 * 5);

        Assert.Equal(0, airport.Cash().DeficitDays);
        Assert.False(airport.Cash().IsBankrupt);
    }

    [Fact]
    public void Each_simulation_keeps_its_own_money()
    {
        var first = TestAirports.Rush();
        var second = TestAirports.Rush();

        RunHours(first, 12);

        Assert.Empty(second.Transactions);
        Assert.Equal(_rules.StartingFunds, second.Cash().Balance);
    }
}
