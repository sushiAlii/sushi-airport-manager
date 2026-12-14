using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class BuildCommandTests
{
    private const int FramesPerHour = 60;

    private static readonly FinanceRules _rules = TestAirports.Sandbox;
    private static readonly SiteId _firstGate = new(1);
    private static readonly SiteId _secondGate = new(2);
    private static readonly SiteId _northTaxiway = new(3);
    private static readonly SiteId _northGate = new(4);

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static void RunHours(AirportSimulation airport, int hours) => TestAirports.RunFor(airport, hours * FramesPerHour);

    private static AirportSimulation Empty(FinanceRules? finance = null) =>
        TestAirports.Live(TestAirports.EmptyTimetable(), DayRules.Calm, TestAirports.Seed, finance ?? _rules);

    private static FinanceRules WithFunds(long units) => _rules with { StartingFunds = Money.FromUnits(units) };

    private static FinanceRules WithReputation(int score) => _rules with { Reputation = _rules.Reputation with { Start = score } };

    private static Money PriceOf(AircraftSizeClass size) => _rules.Prices.GatePriceFor(size);

    private static List<Transaction> Constructions(AirportSimulation airport) =>
        [.. airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.Construction)];

    private static void Build(AirportSimulation airport, SiteId site, AircraftSizeClass? size = null)
    {
        Assert.True(airport.Submit(new BuildFacility(site, size)).IsSuccess);
        airport.Advance(0);
    }

    [Fact]
    public void Building_waits_for_the_next_advance_like_any_command()
    {
        var airport = Empty();

        var receipt = airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Medium));

        Assert.True(receipt.IsSuccess);
        Assert.Equal(1, airport.PendingCommandCount);
        Assert.Equal(_rules.StartingFunds, airport.Cash().Balance);
        Assert.Equal(4, airport.Timetable.Airfield.Gates.Count);
    }

    [Fact]
    public void An_applied_build_charges_the_price_and_adds_the_gate()
    {
        var airport = Empty();

        Build(airport, _firstGate, AircraftSizeClass.Medium);

        var charge = Assert.Single(Constructions(airport));
        Assert.Equal(new Transaction(airport.Now, TransactionKind.Construction, PriceOf(AircraftSizeClass.Medium).Negated(), null), charge);
        Assert.Equal(_rules.StartingFunds.Minus(PriceOf(AircraftSizeClass.Medium)), airport.Cash().Balance);
        Assert.Equal(new Gate(new GateId(5), "B1", new TaxiNodeId(8), AircraftSizeClass.Medium), airport.Timetable.Airfield.Gates[^1]);
        Assert.Null(Assert.Single(airport.CommandLog).Rejected);
    }

    [Fact]
    public void A_build_is_booked_at_the_time_it_is_applied()
    {
        var airport = Empty();
        RunHours(airport, 5);

        Build(airport, _northTaxiway);

        Assert.Equal(Hours(5), airport.Transactions[^1].At);
        Assert.Equal(TransactionKind.Construction, airport.Transactions[^1].Kind);
    }

    [Fact]
    public void A_build_shows_in_the_cash_flow_as_building()
    {
        var airport = Empty();

        Build(airport, _northTaxiway);

        var summary = CashFlow.Over(airport.Transactions, airport.Now, Hours(24));
        Assert.Equal(_rules.Prices.Taxiway, summary.Construction);
        Assert.Equal(Money.Zero, summary.Costs);
    }

    [Fact]
    public void An_unknown_site_is_refused_when_submitted()
    {
        var airport = Empty();

        var refused = airport.Submit(new BuildFacility(new SiteId(99), AircraftSizeClass.Medium));

        Assert.Equal(new BuildRefused(new SiteRefused(new UnknownSite(new SiteId(99)))), refused.Error);
        Assert.Equal(0, airport.PendingCommandCount);
        Assert.Empty(Constructions(airport));
    }

    [Fact]
    public void A_site_behind_a_taxiway_that_is_missing_is_refused()
    {
        var refused = Empty().Submit(new BuildFacility(_northGate, AircraftSizeClass.Medium));

        Assert.Equal(new BuildRefused(new SiteRefused(new SiteNotConnected(_northGate, new TaxiNodeId(10)))), refused.Error);
    }

    [Fact]
    public void A_gate_without_a_size_is_refused()
    {
        var refused = Empty().Submit(new BuildFacility(_firstGate, null));

        Assert.Equal(new BuildRefused(new SiteRefused(new GateSizeRequired(_firstGate))), refused.Error);
    }

    [Fact]
    public void A_gate_size_that_is_not_a_real_size_is_refused_and_does_not_throw()
    {
        var refused = Empty().Submit(new BuildFacility(_firstGate, (AircraftSizeClass)99));

        Assert.Equal(new BuildRefused(new SiteRefused(new GateSizeRequired(_firstGate))), refused.Error);
    }

    [Fact]
    public void Too_little_reputation_refuses_a_big_gate_and_charges_nothing()
    {
        var airport = Empty();

        var refused = airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Heavy));

        Assert.Equal(new BuildRefused(new NeedsReputation(5_500, 5_000)), refused.Error);
        Assert.Empty(Constructions(airport));
    }

    [Fact]
    public void Enough_reputation_allows_the_biggest_gate()
    {
        var airport = Empty(WithReputation(7_000));

        Build(airport, _firstGate, AircraftSizeClass.Super);

        Assert.Equal(AircraftSizeClass.Super, airport.Timetable.Airfield.Gates[^1].MaxSize);
    }

    [Fact]
    public void Too_little_cash_refuses_the_build_and_says_what_it_costs()
    {
        var airport = Empty(WithFunds(100_000));

        var refused = airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Medium));

        Assert.Equal(new BuildRefused(new CannotAfford(PriceOf(AircraftSizeClass.Medium), Money.FromUnits(100_000))), refused.Error);
        Assert.Empty(Constructions(airport));
    }

    [Fact]
    public void A_bankrupt_airport_cannot_build()
    {
        var airport = Empty(WithFunds(1_000));
        RunHours(airport, 72);

        var refused = airport.Submit(new BuildFacility(_northTaxiway, null));

        Assert.Equal(new AirportClosed(), refused.Error);
        Assert.Equal(0, airport.PendingCommandCount);
    }

    [Fact]
    public void Building_the_taxiway_opens_the_gate_sites_behind_it()
    {
        var airport = Empty();
        Build(airport, _northTaxiway);

        var accepted = airport.Submit(new BuildFacility(_northGate, AircraftSizeClass.Light));

        Assert.True(accepted.IsSuccess);
    }

    [Fact]
    public void Building_the_same_site_twice_in_one_frame_charges_once_and_logs_the_second_as_rejected()
    {
        var airport = Empty();

        var first = airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Medium));
        var second = airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Medium));
        airport.Advance(0);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Single(Constructions(airport));
        Assert.Equal(5, airport.Timetable.Airfield.Gates.Count);
        Assert.Null(airport.CommandLog[0].Rejected);
        Assert.Equal(new BuildRefused(new SiteRefused(new SiteAlreadyBuilt(_firstGate))), airport.CommandLog[1].Rejected);
    }

    [Fact]
    public void Two_builds_the_cash_can_only_half_cover_leave_one_built_and_one_rejected_with_no_debt()
    {
        var airport = Empty(WithFunds(150_000));
        var price = PriceOf(AircraftSizeClass.Medium);

        Assert.True(airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Medium)).IsSuccess);
        Assert.True(airport.Submit(new BuildFacility(_secondGate, AircraftSizeClass.Medium)).IsSuccess);
        airport.Advance(0);

        Assert.Single(Constructions(airport));
        Assert.Equal(new BuildRefused(new CannotAfford(price, Money.FromUnits(30_000))), airport.CommandLog[1].Rejected);
        Assert.Equal(Money.FromUnits(30_000), airport.Cash().Balance);
    }

    [Fact]
    public void The_running_cost_rises_by_exactly_the_upkeep_of_what_was_built()
    {
        var airport = Empty();
        var quote = BuildChecker.Check(airport.Timetable.Airfield, _firstGate, AircraftSizeClass.Medium, _rules, _rules.StartingFunds, 10_000).Value;
        RunHours(airport, 2);
        var before = RunningCosts(airport);

        Build(airport, _firstGate, AircraftSizeClass.Medium);
        RunHours(airport, 1);
        var after = RunningCosts(airport);

        Assert.Equal(before[0], before[1]);
        Assert.Equal(before[1].Minus(quote.HourlyUpkeep), after[^1]);
        Assert.Equal(Money.FromUnits(145), quote.HourlyUpkeep);
    }

    [Fact]
    public void A_timetable_made_for_the_old_airfield_is_refused_and_a_rebased_one_is_accepted()
    {
        var airport = Empty();
        var stale = airport.Timetable;

        Build(airport, _firstGate, AircraftSizeClass.Medium);

        Assert.Equal(new AirfieldMismatch(), airport.Submit(new ReplaceTimetable(stale)).Error);

        var rebased = stale.WithAirfield(airport.Timetable.Airfield).Value;

        Assert.True(airport.Submit(new ReplaceTimetable(rebased)).IsSuccess);
    }

    [Fact]
    public void A_slot_on_the_new_gate_flies_once_the_timetable_has_it()
    {
        var airport = Empty();
        Build(airport, _firstGate, AircraftSizeClass.Medium);
        var slot = new TimetableSlot(
            new SlotId(900),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(5),
            Hours(8),
            Hours(9));
        var timetable = airport.Timetable.WithSlot(slot).Value;

        Assert.True(airport.Submit(new ReplaceTimetable(timetable)).IsSuccess);
        RunHours(airport, 24);

        var flight = FlightNumbering.For(new SimulationDay(0), slot.Id);
        Assert.Contains(airport.Ledger.OfType<FlightDeparted>(), departed => departed.Flight == flight);
        Assert.DoesNotContain(airport.Ledger.OfType<FlightDiverted>(), diverted => diverted.Flight == flight);
    }

    [Fact]
    public void Building_a_taxiway_in_the_middle_of_a_busy_day_changes_no_flight()
    {
        var untouched = TestAirports.Rush();
        var grown = TestAirports.Rush();

        RunHours(untouched, 24);
        RunHours(grown, 7);
        Build(grown, _northTaxiway);
        RunHours(grown, 17);

        Assert.Equal(untouched.Ledger, grown.Ledger);
        Assert.Equal(untouched.ReputationChanges, grown.ReputationChanges);
    }

    [Fact]
    public void Splitting_the_frames_differently_gives_the_same_money_and_ledger_after_a_build()
    {
        var whole = TestAirports.Rush();
        var halves = TestAirports.Rush();

        TestAirports.RunFor(whole, 6 * FramesPerHour);
        TestAirports.RunFor(halves, 12 * FramesPerHour, 0.5);
        Build(whole, _firstGate, AircraftSizeClass.Medium);
        Build(halves, _firstGate, AircraftSizeClass.Medium);
        TestAirports.RunFor(whole, 6 * FramesPerHour);
        TestAirports.RunFor(halves, 12 * FramesPerHour, 0.5);

        Assert.Equal(whole.Transactions, halves.Transactions);
        Assert.Equal(whole.Ledger, halves.Ledger);
        Assert.Equal(whole.ReputationChanges, halves.ReputationChanges);
    }

    [Fact]
    public void Building_works_while_the_game_is_paused()
    {
        var airport = Empty();
        var tick = airport.Tick;
        airport.Speed = GameSpeed.Paused;

        airport.Submit(new BuildFacility(_firstGate, AircraftSizeClass.Medium));
        airport.Advance(1.0);

        Assert.Equal(tick, airport.Tick);
        Assert.Equal(5, airport.Timetable.Airfield.Gates.Count);
    }

    [Fact]
    public void A_refused_build_is_described_in_plain_words()
    {
        Assert.Equal(
            "Needs reputation 55, the airport has 50.",
            CommandIssueText.Describe(new BuildRefused(new NeedsReputation(5_500, 5_000))));
    }

    private static List<Money> RunningCosts(AirportSimulation airport) =>
        [.. airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.RunningCost).Select(transaction => transaction.Amount)];
}
