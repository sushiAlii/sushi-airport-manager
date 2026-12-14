using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class LoanCommandTests
{
    private const int FramesPerHour = 60;

    private static readonly FinanceRules _rules = TestAirports.Sandbox;

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static void RunHours(AirportSimulation airport, int hours) => TestAirports.RunFor(airport, hours * FramesPerHour);

    private static AirportSimulation Empty(FinanceRules? finance = null) =>
        new(
            TestAirports.EmptyTimetable(),
            DayRules.Calm,
            ScoringRules.Default,
            finance ?? _rules,
            TestAirports.Seed,
            SimulationTime.Zero);

    private static AirportSimulation Broke() =>
        Empty(_rules with { StartingFunds = Money.FromUnits(1_000) });

    private static AirportSimulation BelowZeroWithRescueStillOpen()
    {
        var airport = Broke();

        RunHours(airport, 24);

        return airport;
    }

    [Fact]
    public void Taking_a_loan_waits_for_the_next_advance_like_any_command()
    {
        var airport = Empty();

        var receipt = airport.Submit(new TakeLoan(LoanTier.Small));

        Assert.True(receipt.IsSuccess);
        Assert.Equal(1, airport.PendingCommandCount);
        Assert.Equal(_rules.StartingFunds, airport.Cash().Balance);
        Assert.Empty(airport.Cash().Loans);
    }

    [Fact]
    public void An_applied_loan_pays_out_the_principal_and_records_the_debt()
    {
        var airport = Empty();
        var offer = _rules.OfferFor(LoanTier.Small);

        airport.Submit(new TakeLoan(LoanTier.Small));
        airport.Advance(0);

        var loan = Assert.Single(airport.Cash().Loans);
        var received = Assert.Single(airport.Transactions);

        Assert.Equal(LoanTier.Small, loan.Tier);
        Assert.Equal(offer.TotalRepayment, loan.Remaining);
        Assert.Equal(offer.Days, loan.DaysLeft);
        Assert.Equal(TransactionKind.LoanReceived, received.Kind);
        Assert.Equal(offer.Principal, received.Amount);
        Assert.Equal(_rules.StartingFunds.Plus(offer.Principal), airport.Cash().Balance);
        Assert.Null(Assert.Single(airport.CommandLog).Rejected);
    }

    [Fact]
    public void A_loan_is_booked_at_the_time_it_is_applied()
    {
        var airport = Empty();
        RunHours(airport, 5);

        airport.Submit(new TakeLoan(LoanTier.Medium));
        airport.Advance(0);

        Assert.Equal(Hours(5), airport.Transactions[^1].At);
    }

    [Fact]
    public void A_tier_that_is_already_active_is_refused_when_submitted()
    {
        var airport = Empty();
        airport.Submit(new TakeLoan(LoanTier.Small));
        airport.Advance(0);

        var second = airport.Submit(new TakeLoan(LoanTier.Small));

        Assert.False(second.IsSuccess);
        Assert.Equal(new LoanRefused(new LoanAlreadyActive(LoanTier.Small)), second.Error);
        Assert.Equal(0, airport.PendingCommandCount);
    }

    [Fact]
    public void Two_loans_of_one_tier_in_one_frame_leave_one_loan_and_one_logged_rejection()
    {
        var airport = Empty();

        var first = airport.Submit(new TakeLoan(LoanTier.Small));
        var second = airport.Submit(new TakeLoan(LoanTier.Small));
        airport.Advance(0);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Single(airport.Cash().Loans);
        Assert.Single(airport.Transactions);
        Assert.Equal(0, airport.PendingCommandCount);
        Assert.Equal(
            [null, new LoanRefused(new LoanAlreadyActive(LoanTier.Small))],
            airport.CommandLog.Select(applied => applied.Rejected));
    }

    [Fact]
    public void A_tier_the_rules_do_not_offer_is_refused_without_stopping_the_game()
    {
        var airport = Empty(_rules with { Menu = [_rules.Menu[0]] });

        var refused = airport.Submit(new TakeLoan(LoanTier.Medium));

        Assert.Equal(new LoanRefused(new LoanNotOffered(LoanTier.Medium)), refused.Error);
        Assert.Empty(airport.Cash().Loans);

        RunHours(airport, 1);
    }

    [Fact]
    public void Different_tiers_can_run_side_by_side()
    {
        var airport = Empty();

        airport.Submit(new TakeLoan(LoanTier.Small));
        airport.Submit(new TakeLoan(LoanTier.Large));
        airport.Advance(0);

        Assert.Equal([LoanTier.Small, LoanTier.Large], airport.Cash().Loans.Select(loan => loan.Tier));
        Assert.All(airport.CommandLog, applied => Assert.Null(applied.Rejected));
    }

    [Fact]
    public void The_rescue_is_refused_while_the_balance_is_not_below_zero()
    {
        var airport = Empty();

        var refused = airport.Submit(new TakeLoan(LoanTier.Emergency));

        Assert.Equal(new LoanRefused(new RescueNotAvailable()), refused.Error);
    }

    [Fact]
    public void The_rescue_is_granted_once_below_zero_and_resets_the_counter()
    {
        var airport = BelowZeroWithRescueStillOpen();

        Assert.Equal(1, airport.Cash().DeficitDays);
        Assert.True(airport.Cash().RescueAvailable);

        var receipt = airport.Submit(new TakeLoan(LoanTier.Emergency));
        airport.Advance(0);

        Assert.True(receipt.IsSuccess);
        Assert.Equal(0, airport.Cash().DeficitDays);
        Assert.Contains(airport.Cash().Loans, loan => loan.Tier == LoanTier.Emergency);
        Assert.False(airport.Cash().RescueAvailable);
    }

    [Fact]
    public void The_rescue_is_not_offered_a_second_time()
    {
        var airport = BelowZeroWithRescueStillOpen();
        airport.Submit(new TakeLoan(LoanTier.Emergency));
        airport.Advance(0);

        var second = airport.Submit(new TakeLoan(LoanTier.Emergency));

        Assert.False(second.IsSuccess);
    }

    [Fact]
    public void A_rescued_airport_survives_what_would_have_been_the_third_negative_midnight()
    {
        var airport = BelowZeroWithRescueStillOpen();
        airport.Submit(new TakeLoan(LoanTier.Emergency));

        RunHours(airport, 72);

        Assert.False(airport.Cash().IsBankrupt);
    }

    [Fact]
    public void A_bankrupt_airport_refuses_every_command()
    {
        var airport = Broke();
        RunHours(airport, 72);

        var loan = airport.Submit(new TakeLoan(LoanTier.Small));
        var rescue = airport.Submit(new TakeLoan(LoanTier.Emergency));
        var timetable = airport.Submit(new ReplaceTimetable(airport.Timetable));

        Assert.Equal(new AirportClosed(), loan.Error);
        Assert.Equal(new AirportClosed(), rescue.Error);
        Assert.Equal(new AirportClosed(), timetable.Error);
        Assert.Equal(0, airport.PendingCommandCount);
    }

    [Fact]
    public void An_instalment_is_paid_at_each_midnight_until_the_loan_is_repaid()
    {
        var airport = Empty();
        var offer = _rules.OfferFor(LoanTier.Small);
        airport.Submit(new TakeLoan(LoanTier.Small));

        RunHours(airport, 24 * offer.Days);

        var instalments = airport.Transactions.Where(transaction => transaction.Kind == TransactionKind.LoanInstalment).ToList();

        Assert.Equal(offer.Days, instalments.Count);
        Assert.Equal(Enumerable.Range(1, offer.Days).Select(day => Hours(24 * day)), instalments.Select(instalment => instalment.At));
        Assert.Equal(offer.TotalRepayment.Negated(), Money.Sum(instalments.Select(instalment => instalment.Amount)));
        Assert.Empty(airport.Cash().Loans);
    }

    [Fact]
    public void The_balance_still_equals_the_starting_funds_plus_every_transaction_with_loans_running()
    {
        var airport = Empty();
        airport.Submit(new TakeLoan(LoanTier.Small));
        airport.Submit(new TakeLoan(LoanTier.Medium));

        RunHours(airport, 24 * 4);

        Assert.Equal(
            _rules.StartingFunds.Plus(Money.Sum(airport.Transactions.Select(transaction => transaction.Amount))),
            airport.Cash().Balance);
    }

    [Fact]
    public void The_same_commands_on_the_same_seed_give_the_same_log_and_the_same_money()
    {
        var first = TestAirports.Rush(calm: false);
        var second = TestAirports.Rush(calm: false);

        foreach (var airport in new[] { first, second })
        {
            airport.Submit(new TakeLoan(LoanTier.Large));
            airport.Submit(new TakeLoan(LoanTier.Large));
            RunHours(airport, 48);
        }

        Assert.Equal(first.CommandLog, second.CommandLog);
        Assert.Equal(first.Transactions, second.Transactions);
    }

    [Fact]
    public void Each_command_issue_has_a_plain_sentence()
    {
        Assert.Equal("That timetable belongs to a different airfield.", CommandIssueText.Describe(new AirfieldMismatch()));
        Assert.Equal("The airport is bankrupt, so nothing can be changed.", CommandIssueText.Describe(new AirportClosed()));
        Assert.Equal(
            "The Medium loan is already active.",
            CommandIssueText.Describe(new LoanRefused(new LoanAlreadyActive(LoanTier.Medium))));
    }
}
