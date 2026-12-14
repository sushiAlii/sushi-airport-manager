using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Reputation;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirportReputationTests
{
    private const int MinutesToRun = 24 * 60;
    private const int BurstFlights = 40;

    private static readonly ReputationRules _steady = ReputationRules.Default with
    {
        Floor = 0,
        OnTimeGain = 1,
        LatePenalty = 1,
        DiversionPenalty = 1,
    };

    private static Timetable OneMediumFlight() =>
        Timetable.Create(
            [
                new TimetableSlot(
                    new SlotId(1),
                    new AirlineId(1),
                    AircraftSizeClass.Medium,
                    SampleAirfields.Prototype().Gates.First(gate => gate.MaxSize >= AircraftSizeClass.Medium).Id,
                    SimulationTime.FromSeconds(6 * 3_600),
                    SimulationTime.FromSeconds(8 * 3_600)),
            ],
            SampleAirfields.Prototype()).Value;

    private static FinanceRules WithReputation(ReputationRules rules) => TestAirports.Sandbox with { Reputation = rules };

    private static AirportSimulation Run(Timetable timetable, ReputationRules rules, ulong seed = TestAirports.Seed)
    {
        var airport = TestAirports.Live(timetable, DayRules.Calm, seed, WithReputation(rules));

        TestAirports.RunFor(airport, MinutesToRun);

        return airport;
    }

    [Fact]
    public void A_new_airport_reports_its_starting_reputation_and_no_fee_change_at_neutral()
    {
        var airport = TestAirports.Rush(finance: FinanceRules.NewCeo with { StartingFunds = Money.FromUnits(1_000_000_000) });

        Assert.Equal(new ReputationPosition(ReputationRules.Neutral, 0), airport.Reputation());
        Assert.Empty(airport.ReputationChanges);
    }

    [Theory]
    [InlineData(3_500)]
    [InlineData(5_000)]
    [InlineData(7_000)]
    public void The_starting_reputation_comes_from_the_background(int start)
    {
        var background = start switch
        {
            3_500 => FinanceRules.DecliningAirportHeir,
            5_000 => FinanceRules.NewCeo,
            _ => FinanceRules.FunctioningAirportHeir,
        };

        var airport = TestAirports.Rush(finance: background with { StartingFunds = Money.FromUnits(1_000_000_000) });

        Assert.Equal(start, airport.Reputation().Score);
    }

    [Fact]
    public void A_calm_flight_earns_one_on_time_arrival_and_one_on_time_departure()
    {
        var airport = Run(OneMediumFlight(), _steady);

        Assert.Equal(
            [ReputationReason.ArrivedOnTime, ReputationReason.DepartedOnTime],
            airport.ReputationChanges.Select(change => change.Reason));
        Assert.Equal(_steady.Start + 2, airport.Reputation().Score);
    }

    [Fact]
    public void Each_change_is_stamped_with_its_flight_and_the_time_of_the_milestone_and_never_runs_ahead_of_the_clock()
    {
        var airport = Run(OneMediumFlight(), _steady);

        Assert.All(airport.ReputationChanges, change => Assert.Equal(new FlightId(1), change.Flight));
        Assert.All(airport.ReputationChanges, change => Assert.True(change.At <= airport.Now));
        Assert.Equal(
            airport.ReputationChanges.Select(change => change.At).Order().ToList(),
            airport.ReputationChanges.Select(change => change.At).ToList());
    }

    [Fact]
    public void A_busy_day_records_one_change_for_every_on_time_late_and_diverted_outcome()
    {
        var airport = Run(TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights)), _steady, seed: 1);

        var inBlock = airport.Milestones.Count(milestone => milestone.Kind == MilestoneKind.InBlock);
        var offBlock = airport.Milestones.Count(milestone => milestone.Kind == MilestoneKind.OffBlock);
        var arrivedLate = airport.Ledger.OfType<ArrivedLate>().Count();
        var departedLate = airport.Ledger.OfType<DepartedLate>().Count();
        var diverted = airport.Ledger.OfType<FlightDiverted>().Count();

        Assert.True(diverted > 0);
        Assert.Equal(diverted, Count(airport, ReputationReason.Diverted));
        Assert.Equal(arrivedLate, Count(airport, ReputationReason.ArrivedLate));
        Assert.Equal(departedLate, Count(airport, ReputationReason.DepartedLate));
        Assert.Equal(inBlock - arrivedLate, Count(airport, ReputationReason.ArrivedOnTime));
        Assert.Equal(offBlock - departedLate, Count(airport, ReputationReason.DepartedOnTime));
    }

    [Fact]
    public void The_changes_of_a_busy_day_are_in_time_order()
    {
        var airport = Run(TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights)), ReputationRules.Default, seed: 1);

        Assert.True(airport.ReputationChanges.Count > 1);
        Assert.Equal(
            airport.ReputationChanges.Select(change => change.At).Order().ToList(),
            airport.ReputationChanges.Select(change => change.At).ToList());
    }

    [Fact]
    public void A_busy_day_with_diversions_leaves_reputation_below_the_start()
    {
        var airport = Run(TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights)), ReputationRules.Default, seed: 1);

        Assert.True(airport.Reputation().Score < ReputationRules.Default.Start);
        Assert.True(airport.Reputation().Score >= ReputationRules.Default.Floor);
    }

    [Fact]
    public void The_score_is_always_the_start_plus_the_changes()
    {
        var airport = Run(TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights)), ReputationRules.Default, seed: 1);

        Assert.Equal(
            ReputationRules.Default.Start + airport.ReputationChanges.Sum(change => change.Delta),
            airport.Reputation().Score);
    }

    [Fact]
    public void Reputation_does_not_depend_on_how_the_frames_are_split()
    {
        var timetable = TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights));
        var whole = TestAirports.Live(timetable, DayRules.Default, 1, WithReputation(ReputationRules.Default));
        var halves = TestAirports.Live(timetable, DayRules.Default, 1, WithReputation(ReputationRules.Default));

        TestAirports.RunFor(whole, MinutesToRun);
        TestAirports.RunFor(halves, MinutesToRun / 2);
        TestAirports.RunFor(halves, MinutesToRun / 2);

        Assert.Equal(whole.ReputationChanges, halves.ReputationChanges);
        Assert.Equal(whole.Reputation(), halves.Reputation());
    }

    [Fact]
    public void A_high_reputation_raises_both_fees_by_the_bonus()
    {
        var rules = ReputationRules.Default with { Start = ReputationRules.Max, OnTimeGain = 0 };
        var airport = Run(OneMediumFlight(), rules);
        var landing = ScoringRules.Default.Fees.LandingFeeFor(AircraftSizeClass.Medium);
        var passengers = ScoringRules.Default.Fees.PassengerRevenueFor(AircraftSizeClass.Medium);

        Assert.Equal(landing.Plus(landing.Share(700)), AmountOf(airport, TransactionKind.LandingFee));
        Assert.Equal(passengers.Plus(passengers.Share(700)), AmountOf(airport, TransactionKind.PassengerFees));
    }

    [Fact]
    public void A_low_reputation_takes_the_cut_off_both_fees()
    {
        var rules = ReputationRules.Default with { Start = ReputationRules.Default.Floor, OnTimeGain = 0 };
        var airport = Run(OneMediumFlight(), rules);
        var landing = ScoringRules.Default.Fees.LandingFeeFor(AircraftSizeClass.Medium);
        var passengers = ScoringRules.Default.Fees.PassengerRevenueFor(AircraftSizeClass.Medium);

        Assert.Equal(landing.Plus(landing.Share(-560)), AmountOf(airport, TransactionKind.LandingFee));
        Assert.Equal(passengers.Plus(passengers.Share(-560)), AmountOf(airport, TransactionKind.PassengerFees));
    }

    [Fact]
    public void A_neutral_reputation_books_the_plain_fees()
    {
        var rules = ReputationRules.Default with { OnTimeGain = 0 };
        var airport = Run(OneMediumFlight(), rules);

        Assert.Equal(ScoringRules.Default.Fees.LandingFeeFor(AircraftSizeClass.Medium), AmountOf(airport, TransactionKind.LandingFee));
        Assert.Equal(ScoringRules.Default.Fees.PassengerRevenueFor(AircraftSizeClass.Medium), AmountOf(airport, TransactionKind.PassengerFees));
    }

    [Fact]
    public void Costs_are_not_changed_by_reputation()
    {
        var best = Run(OneMediumFlight(), ReputationRules.Default with { Start = ReputationRules.Max, OnTimeGain = 0 });
        var worst = Run(OneMediumFlight(), ReputationRules.Default with { Start = ReputationRules.Default.Floor, OnTimeGain = 0 });

        Assert.Equal(CostsOf(best), CostsOf(worst));
    }

    [Fact]
    public void Editing_the_timetable_does_not_move_reputation()
    {
        var airport = TestAirports.Live(OneMediumFlight(), DayRules.Calm, TestAirports.Seed, WithReputation(_steady));

        airport.Submit(new ReplaceTimetable(TestAirports.EmptyTimetable()));
        TestAirports.RunFor(airport, 60);

        Assert.Empty(airport.ReputationChanges);
        Assert.Equal(_steady.Start, airport.Reputation().Score);
    }

    private static int Count(AirportSimulation airport, ReputationReason reason) =>
        airport.ReputationChanges.Count(change => change.Reason == reason);

    private static Money AmountOf(AirportSimulation airport, TransactionKind kind) =>
        Assert.Single(airport.Transactions, transaction => transaction.Kind == kind).Amount;

    private static Money CostsOf(AirportSimulation airport) =>
        Money.Sum(airport.Transactions
            .Where(transaction => transaction.Kind is TransactionKind.MovementCost or TransactionKind.RunningCost)
            .Select(transaction => transaction.Amount));
}
