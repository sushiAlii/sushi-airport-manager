using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Reputation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ReputationTextTests
{
    private static ReputationChange Change(int seconds, ReputationReason reason, int delta) =>
        new(SimulationTime.FromSeconds(seconds), new FlightId(1), reason, delta);

    [Fact]
    public void The_score_line_shows_one_decimal_out_of_one_hundred()
    {
        Assert.Equal("Reputation: 52.0 / 100", ReputationText.ScoreLine(new ReputationPosition(5_200, 0)));
        Assert.Equal("Reputation: 10.5 / 100", ReputationText.ScoreLine(new ReputationPosition(1_050, -560)));
        Assert.Equal("Reputation: 100.0 / 100", ReputationText.ScoreLine(new ReputationPosition(ReputationRules.Max, 700)));
    }

    [Fact]
    public void The_fee_line_says_no_change_at_neutral_and_signs_the_percentage_otherwise()
    {
        Assert.Equal("Fees: no change", ReputationText.FeeLine(new ReputationPosition(5_000, 0)));
        Assert.Equal("Fees: +0.6%", ReputationText.FeeLine(new ReputationPosition(5_450, 60)));
        Assert.Equal("Fees: -5.6%", ReputationText.FeeLine(new ReputationPosition(1_000, -560)));
    }

    [Fact]
    public void Changes_are_summed_by_reason_group_over_the_window()
    {
        var changes = new[]
        {
            Change(100, ReputationReason.ArrivedOnTime, 20),
            Change(200, ReputationReason.DepartedOnTime, 20),
            Change(300, ReputationReason.ArrivedLate, -60),
            Change(400, ReputationReason.DepartedLate, -60),
            Change(500, ReputationReason.Diverted, -600),
        };

        var summary = ReputationActivity.Over(changes, SimulationTime.FromSeconds(500), SimulationTime.FromSeconds(1_000));

        Assert.Equal(new ReputationSummary(40, -120, -600), summary);
        Assert.Equal(-680, summary.Total);
    }

    [Fact]
    public void Changes_outside_the_window_are_left_out_and_the_window_start_is_exclusive()
    {
        var changes = new[]
        {
            Change(100, ReputationReason.Diverted, -600),
            Change(200, ReputationReason.ArrivedLate, -60),
            Change(300, ReputationReason.ArrivedOnTime, 20),
        };

        var summary = ReputationActivity.Over(changes, SimulationTime.FromSeconds(300), SimulationTime.FromSeconds(100));

        Assert.Equal(new ReputationSummary(20, 0, 0), summary);
    }

    [Fact]
    public void Changes_after_now_are_ignored()
    {
        var changes = new[] { Change(100, ReputationReason.ArrivedOnTime, 20), Change(900, ReputationReason.Diverted, -600) };

        var summary = ReputationActivity.Over(changes, SimulationTime.FromSeconds(500), SimulationTime.FromSeconds(1_000));

        Assert.Equal(new ReputationSummary(20, 0, 0), summary);
    }

    [Fact]
    public void An_empty_window_summarises_to_zero()
    {
        Assert.Equal(new ReputationSummary(0, 0, 0), ReputationActivity.Over([], SimulationTime.FromSeconds(500), SimulationTime.FromSeconds(100)));
    }

    [Fact]
    public void The_reason_lines_list_only_what_moved_in_a_fixed_order_with_signed_amounts()
    {
        Assert.Equal(
            ["On time: +3.2", "Late: -1.2", "Diverted: -6.0"],
            ReputationText.ReasonLines(new ReputationSummary(320, -120, -600)));
        Assert.Equal(["Late: -0.6"], ReputationText.ReasonLines(new ReputationSummary(0, -60, 0)));
    }

    [Fact]
    public void The_reason_lines_say_so_when_nothing_moved()
    {
        Assert.Equal(["Nothing has moved it lately"], ReputationText.ReasonLines(new ReputationSummary(0, 0, 0)));
    }

    [Fact]
    public void The_three_backgrounds_start_with_rising_reputation_inside_the_limits()
    {
        var declining = FinanceRules.DecliningAirportHeir.Reputation;
        var ceo = FinanceRules.NewCeo.Reputation;
        var functioning = FinanceRules.FunctioningAirportHeir.Reputation;

        Assert.Equal(3_500, declining.Start);
        Assert.Equal(5_000, ceo.Start);
        Assert.Equal(7_000, functioning.Start);
        Assert.All([declining, ceo, functioning], rules => Assert.InRange(rules.Start, rules.Floor, ReputationRules.Max));
    }

    [Fact]
    public void The_default_rules_make_a_diversion_cost_more_than_a_late_flight_and_a_late_flight_more_than_an_on_time_one_earns()
    {
        var rules = ReputationRules.Default;

        Assert.True(rules.DiversionPenalty > rules.LatePenalty);
        Assert.True(rules.LatePenalty > rules.OnTimeGain);
        Assert.InRange(rules.Floor, 1, rules.Start - 1);
    }
}
