using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Reputation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ReputationBookTests
{
    private static readonly ReputationRules _rules = ReputationRules.Default;

    private static void Record(ReputationBook book, ReputationReason reason, int flight = 1, int seconds = 0) =>
        book.Record(reason, new FlightId(flight), SimulationTime.FromSeconds(seconds));

    [Fact]
    public void A_new_book_starts_at_the_rules_start_with_no_changes()
    {
        var book = new ReputationBook(_rules);

        Assert.Equal(_rules.Start, book.Score);
        Assert.Empty(book.Changes);
    }

    [Theory]
    [InlineData(ReputationReason.ArrivedOnTime)]
    [InlineData(ReputationReason.DepartedOnTime)]
    public void An_on_time_movement_raises_reputation_a_little(ReputationReason reason)
    {
        var book = new ReputationBook(_rules);

        Record(book, reason, flight: 7, seconds: 90);

        Assert.Equal(_rules.Start + _rules.OnTimeGain, book.Score);
        var change = Assert.Single(book.Changes);
        Assert.Equal(new ReputationChange(SimulationTime.FromSeconds(90), new FlightId(7), reason, _rules.OnTimeGain), change);
    }

    [Theory]
    [InlineData(ReputationReason.ArrivedLate)]
    [InlineData(ReputationReason.DepartedLate)]
    public void A_late_movement_lowers_reputation(ReputationReason reason)
    {
        var book = new ReputationBook(_rules);

        Record(book, reason);

        Assert.Equal(_rules.Start - _rules.LatePenalty, book.Score);
        Assert.Equal(-_rules.LatePenalty, Assert.Single(book.Changes).Delta);
    }

    [Fact]
    public void A_diversion_lowers_reputation_much_more_than_a_late_flight()
    {
        var book = new ReputationBook(_rules);

        Record(book, ReputationReason.Diverted);

        Assert.Equal(_rules.Start - _rules.DiversionPenalty, book.Score);
        Assert.True(_rules.DiversionPenalty > _rules.LatePenalty);
    }

    [Fact]
    public void Reputation_falls_faster_than_it_recovers()
    {
        var book = new ReputationBook(_rules);

        Record(book, ReputationReason.ArrivedLate);
        Record(book, ReputationReason.DepartedOnTime);
        Record(book, ReputationReason.ArrivedOnTime);

        Assert.True(book.Score < _rules.Start);
        Assert.True(_rules.LatePenalty >= 3 * _rules.OnTimeGain);
    }

    [Fact]
    public void Reputation_never_falls_below_the_floor_and_the_changes_stop_at_the_floor()
    {
        var book = new ReputationBook(_rules);

        for (var flight = 1; flight <= 100; flight++)
        {
            Record(book, ReputationReason.Diverted, flight);
        }

        Assert.Equal(_rules.Floor, book.Score);
        Assert.Equal(_rules.Floor - _rules.Start, book.Changes.Sum(change => change.Delta));
        Assert.DoesNotContain(book.Changes, change => change.Delta == 0);
    }

    [Fact]
    public void A_partial_step_at_the_floor_is_recorded_as_the_amount_actually_applied()
    {
        var rules = _rules with { Start = _rules.Floor + 10 };
        var book = new ReputationBook(rules);

        Record(book, ReputationReason.Diverted);

        Assert.Equal(rules.Floor, book.Score);
        Assert.Equal(-10, Assert.Single(book.Changes).Delta);
    }

    [Fact]
    public void Reputation_never_rises_above_the_maximum()
    {
        var book = new ReputationBook(_rules with { Start = ReputationRules.Max - 5 });

        Record(book, ReputationReason.ArrivedOnTime);
        Record(book, ReputationReason.DepartedOnTime);

        Assert.Equal(ReputationRules.Max, book.Score);
        Assert.Equal(5, Assert.Single(book.Changes).Delta);
    }

    [Fact]
    public void The_score_is_always_the_start_plus_the_recorded_changes()
    {
        var book = new ReputationBook(_rules);
        var reasons = Enum.GetValues<ReputationReason>();

        for (var flight = 1; flight <= 500; flight++)
        {
            Record(book, reasons[(flight * 7) % reasons.Length], flight, flight);
        }

        Assert.Equal(_rules.Start + book.Changes.Sum(change => change.Delta), book.Score);
    }

    [Fact]
    public void The_position_reports_the_score_and_the_fee_change_it_earns()
    {
        var book = new ReputationBook(_rules with { Start = ReputationRules.Max });

        var position = book.Position();

        Assert.Equal(ReputationRules.Max, position.Score);
        Assert.Equal(_rules.FeeBonusBasisPoints, position.FeeBasisPoints);
    }

    [Fact]
    public void A_neutral_reputation_leaves_fees_unchanged()
    {
        var book = new ReputationBook(_rules with { Start = ReputationRules.Neutral });

        Assert.Equal(Money.FromUnits(1_000), book.Adjust(Money.FromUnits(1_000)));
    }

    [Fact]
    public void A_high_reputation_adds_the_bonus_to_fees_and_a_low_one_takes_the_cut_off()
    {
        var best = new ReputationBook(_rules with { Start = ReputationRules.Max });
        var worst = new ReputationBook(_rules with { Start = _rules.Floor });

        Assert.Equal(Money.FromUnits(1_070), best.Adjust(Money.FromUnits(1_000)));
        Assert.Equal(Money.FromUnits(1_000).Minus(Money.FromUnits(1_000).Share(560)), worst.Adjust(Money.FromUnits(1_000)));
    }

    [Fact]
    public void The_fee_change_stays_inside_the_bonus_and_cut_limits_and_rises_with_reputation()
    {
        var previous = int.MinValue;

        for (var score = _rules.Floor; score <= ReputationRules.Max; score += 100)
        {
            var basisPoints = _rules.FeeBasisPointsAt(score);

            Assert.InRange(basisPoints, -_rules.FeeCutBasisPoints, _rules.FeeBonusBasisPoints);
            Assert.True(basisPoints >= previous);
            previous = basisPoints;
        }
    }

    [Fact]
    public void The_fee_change_is_zero_at_neutral_and_exact_at_the_ends()
    {
        Assert.Equal(0, _rules.FeeBasisPointsAt(ReputationRules.Neutral));
        Assert.Equal(_rules.FeeBonusBasisPoints, _rules.FeeBasisPointsAt(ReputationRules.Max));
        Assert.Equal(-_rules.FeeCutBasisPoints, _rules.FeeBasisPointsAt(0));
        Assert.Equal(-560, _rules.FeeBasisPointsAt(_rules.Floor));
    }

    [Fact]
    public void Fee_adjustment_rounds_toward_zero_so_it_never_invents_money()
    {
        var best = new ReputationBook(_rules with { Start = ReputationRules.Max });
        var worst = new ReputationBook(_rules with { Start = _rules.Floor });

        Assert.Equal(new Money(107), best.Adjust(new Money(100)));
        Assert.Equal(new Money(95), worst.Adjust(new Money(100)));
        Assert.Equal(new Money(100), new ReputationBook(_rules with { Start = 5_001 }).Adjust(new Money(100)));
    }

    [Theory]
    [MemberData(nameof(UnusableRules))]
    public void Unusable_rules_are_rejected(ReputationRules rules)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReputationBook(rules));
    }

    public static TheoryData<ReputationRules> UnusableRules() => new()
    {
        ReputationRules.Default with { Floor = ReputationRules.Max },
        ReputationRules.Default with { Floor = -1 },
        ReputationRules.Default with { Start = ReputationRules.Default.Floor - 1 },
        ReputationRules.Default with { Start = ReputationRules.Max + 1 },
        ReputationRules.Default with { OnTimeGain = -1 },
        ReputationRules.Default with { LatePenalty = -1 },
        ReputationRules.Default with { DiversionPenalty = -1 },
        ReputationRules.Default with { FeeCutBasisPoints = 10_001 },
        ReputationRules.Default with { FeeBonusBasisPoints = -1 },
    };
}
