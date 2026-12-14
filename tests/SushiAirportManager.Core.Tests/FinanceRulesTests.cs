using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Tests;

public sealed class FinanceRulesTests
{
    private const int GameHoursPerDay = 24;
    private const int ReferenceTurnaroundsPerGateDay = 3;
    private const double MinimumPaybackDays = 20;
    private const double MaximumPaybackDays = 45;
    private const double MinimumCostShareOfRevenue = 0.75;
    private const double MaximumCostShareOfRevenue = 0.90;
    private const int DaysTheSmallestBudgetMustCoverWithNoIncome = 7;

    private static readonly AircraftSizeClass[] _sizes = Enum.GetValues<AircraftSizeClass>();

    [Fact]
    public void The_three_backgrounds_start_with_a_small_a_mid_and_a_large_budget()
    {
        Assert.True(FinanceRules.DecliningAirportHeir.StartingFunds < FinanceRules.NewCeo.StartingFunds);
        Assert.True(FinanceRules.NewCeo.StartingFunds < FinanceRules.FunctioningAirportHeir.StartingFunds);
    }

    [Fact]
    public void The_backgrounds_differ_only_in_their_budget()
    {
        var small = FinanceRules.DecliningAirportHeir;
        var large = FinanceRules.FunctioningAirportHeir;

        Assert.Same(small.Costs, large.Costs);
        Assert.Same(small.Prices, large.Prices);
        Assert.Same(small.Menu, large.Menu);
        Assert.Equal(small.Rescue, large.Rescue);
        Assert.Equal(small.GraceDays, large.GraceDays);
    }

    [Fact]
    public void The_smallest_budget_covers_a_week_of_running_costs_with_no_income()
    {
        var weekOfCapacityCosts = RunningCosts.Default
            .HourlyFor(SampleAirfields.Prototype())
            .Times(GameHoursPerDay * DaysTheSmallestBudgetMustCoverWithNoIncome);

        Assert.True(FinanceRules.DecliningAirportHeir.StartingFunds >= weekOfCapacityCosts);
    }

    [Fact]
    public void The_grace_window_is_a_few_days_long()
    {
        Assert.InRange(FinanceRules.NewCeo.GraceDays, 2, 7);
    }

    [Fact]
    public void The_menu_has_one_offer_per_tier_with_rising_principal_and_rising_rates()
    {
        var menu = FinanceRules.NewCeo.Menu;

        Assert.Equal([LoanTier.Small, LoanTier.Medium, LoanTier.Large], menu.Select(offer => offer.Tier));
        Assert.True(menu[0].Principal < menu[1].Principal && menu[1].Principal < menu[2].Principal);
        Assert.True(menu[0].InterestBasisPoints < menu[1].InterestBasisPoints && menu[1].InterestBasisPoints < menu[2].InterestBasisPoints);
    }

    [Fact]
    public void The_rescue_is_the_harshest_offer()
    {
        var rules = FinanceRules.NewCeo;

        Assert.Equal(LoanTier.Emergency, rules.Rescue.Tier);
        Assert.All(rules.Menu, offer => Assert.True(rules.Rescue.InterestBasisPoints > offer.InterestBasisPoints));
    }

    [Fact]
    public void Offers_are_found_by_tier_and_an_unknown_tier_is_rejected()
    {
        var rules = FinanceRules.NewCeo;

        Assert.Equal(rules.Menu[1], rules.OfferFor(LoanTier.Medium));
        Assert.Equal(rules.Rescue, rules.OfferFor(LoanTier.Emergency));
        Assert.Throws<ArgumentOutOfRangeException>(() => rules.OfferFor((LoanTier)99));
    }

    [Fact]
    public void Every_offer_owes_more_than_it_pays_out_and_takes_more_than_a_day_to_repay()
    {
        var rules = FinanceRules.NewCeo;

        Assert.All([.. rules.Menu, rules.Rescue], offer =>
        {
            Assert.True(offer.TotalRepayment > offer.Principal);
            Assert.True(offer.Days > 1);
        });
    }

    [Fact]
    public void An_offer_must_last_at_least_a_day_and_pay_out_something()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LoanOffer(LoanTier.Small, Money.FromUnits(1), 300, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LoanOffer(LoanTier.Small, Money.Zero, 300, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LoanOffer(LoanTier.Small, Money.FromUnits(1), -1, 10));
    }

    [Fact]
    public void Running_costs_are_the_runway_plus_every_taxiway_edge_plus_every_gate_by_size()
    {
        var airfield = SampleAirfields.Prototype();
        var costs = RunningCosts.Default;

        var expected = costs.RunwayPerHour.Times(airfield.Runways.Count)
            .Plus(costs.TaxiwayPerHour.Times(airfield.Taxiways.Count))
            .Plus(Money.Sum(airfield.Gates.Select(gate => costs.GatePerHourFor(gate.MaxSize))));

        Assert.Equal(expected, costs.HourlyFor(airfield));
    }

    [Fact]
    public void Every_gate_costs_money_to_keep_even_when_it_is_empty_and_bigger_gates_cost_more()
    {
        var costs = RunningCosts.Default;
        var perHour = _sizes.Select(costs.GatePerHourFor).ToList();

        Assert.All(perHour, cost => Assert.True(cost > Money.Zero));
        Assert.Equal(perHour.OrderBy(cost => cost), perHour);
    }

    [Fact]
    public void Another_gate_and_its_taxiway_add_to_the_hourly_cost()
    {
        var costs = RunningCosts.Default;

        var added = costs.HourlyFor(TestAirfields.ManyGates(5)).Minus(costs.HourlyFor(TestAirfields.ManyGates(4)));

        Assert.Equal(costs.GatePerHourFor(AircraftSizeClass.Super).Plus(costs.TaxiwayPerHour), added);
    }

    [Fact]
    public void Each_runway_adds_its_own_hourly_cost()
    {
        var costs = RunningCosts.Default;

        var expected = costs.RunwayPerHour.Times(2)
            .Plus(costs.TaxiwayPerHour.Times(3))
            .Plus(costs.GatePerHourFor(AircraftSizeClass.Super));

        Assert.Equal(expected, costs.HourlyFor(TestAirfields.TwoRunways()));
    }

    [Fact]
    public void A_movement_costs_more_for_a_bigger_aircraft()
    {
        var perMovement = _sizes.Select(RunningCosts.Default.PerMovementFor).ToList();

        Assert.All(perMovement, cost => Assert.True(cost > Money.Zero));
        Assert.Equal(perMovement.OrderBy(cost => cost), perMovement);
    }

    [Fact]
    public void A_calm_morning_rush_costs_between_three_quarters_and_nine_tenths_of_what_it_earns()
    {
        var schedule = SampleSchedules.MorningRush();
        var day = new DaySimulation(schedule, DayRules.Calm, seed: 1);
        day.RunToEnd();
        var revenue = DayScoring.Score(schedule, day.Outcomes, ScoringRules.Default).Revenue;
        var flights = schedule.Flights.ToDictionary(flight => flight.Id);

        var movementCosts = Money.Sum(day.Outcomes
            .Where(outcome => outcome.Status != FlightStatus.Diverted)
            .Select(outcome => RunningCosts.Default.PerMovementFor(flights[outcome.Flight].Size).Times(2)));
        var capacityCosts = RunningCosts.Default.HourlyFor(schedule.Airfield).Times(GameHoursPerDay);
        var share = capacityCosts.Plus(movementCosts).Cents / (double)revenue.Cents;

        Assert.InRange(share, MinimumCostShareOfRevenue, MaximumCostShareOfRevenue);
    }

    [Fact]
    public void Build_prices_are_positive_and_rise_with_gate_size()
    {
        var prices = BuildPrices.Default;
        var gatePrices = _sizes.Select(prices.GatePriceFor).ToList();

        Assert.All(gatePrices, price => Assert.True(price > Money.Zero));
        Assert.Equal(gatePrices.OrderBy(price => price), gatePrices);
        Assert.True(prices.Taxiway > Money.Zero);
    }

    [Fact]
    public void A_runway_costs_more_than_any_single_gate_or_taxiway()
    {
        var prices = BuildPrices.Default;

        Assert.True(prices.Runway > prices.GatePriceFor(AircraftSizeClass.Super));
        Assert.True(prices.Runway > prices.Taxiway);
    }

    [Theory]
    [InlineData(AircraftSizeClass.Light)]
    [InlineData(AircraftSizeClass.Medium)]
    [InlineData(AircraftSizeClass.Heavy)]
    [InlineData(AircraftSizeClass.Super)]
    public void Every_gate_size_pays_for_itself_in_a_similar_number_of_days_so_none_is_a_trap_or_a_free_win(AircraftSizeClass size)
    {
        var costs = RunningCosts.Default;
        var fees = ScoringRules.Default.Fees;
        var earnedPerTurnaround = fees.LandingFeeFor(size).Plus(fees.PassengerRevenueFor(size));
        var contribution = earnedPerTurnaround.Minus(costs.PerMovementFor(size).Times(2));
        var upkeepPerDay = costs.GatePerHourFor(size).Times(GameHoursPerDay);
        var netPerDay = contribution.Times(ReferenceTurnaroundsPerGateDay).Minus(upkeepPerDay);

        var paybackDays = BuildPrices.Default.GatePriceFor(size).Cents / (double)netPerDay.Cents;

        Assert.True(netPerDay > Money.Zero);
        Assert.InRange(paybackDays, MinimumPaybackDays, MaximumPaybackDays);
    }
}
