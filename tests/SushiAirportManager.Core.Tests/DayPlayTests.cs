using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DayPlayTests
{
    private static readonly DayRules _overloaded = DayRules.Default with { MaxHolding = SimulationTime.FromSeconds(60) };

    private static Schedule Busy => TestSchedules.Busy(seed: 5, flightCount: 70);

    private static string Describe(FlightProblem problem) =>
        problem switch
        {
            LateArrival late => $"late-arrival|{late.Flight.Value}|{late.Delay.Milliseconds}|{late.MainCause}",
            LateDeparture late => $"late-departure|{late.Flight.Value}|{late.Delay.Milliseconds}|{late.MainCause}",
            Diverted diverted => $"diverted|{diverted.Flight.Value}|{diverted.LostRevenue.Cents}|{diverted.MainCause}",
            _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, null),
        };

    private static DayResult Play(Schedule schedule, DayRules rules, ulong seed) =>
        Day.Play(schedule, rules, ScoringRules.Default, seed);

    private static Money FeesOfEveryFlight(Schedule schedule)
    {
        var fees = ScoringRules.Default.Fees;

        return Money.Sum(schedule.Flights.Select(flight =>
            fees.LandingFeeFor(flight.Size).Plus(fees.PassengerRevenueFor(flight.Size))));
    }

    [Fact]
    public void The_same_seed_gives_the_same_score()
    {
        var first = Play(Busy, DayRules.Default, seed: 42).Score;
        var second = Play(Busy, DayRules.Default, seed: 42).Score;

        Assert.Equal(first.Revenue, second.Revenue);
        Assert.Equal(first.ArrivalOnTimeRate, second.ArrivalOnTimeRate);
        Assert.Equal(first.DepartureOnTimeRate, second.DepartureOnTimeRate);
        Assert.True(first.Problems.Select(Describe).SequenceEqual(second.Problems.Select(Describe), StringComparer.Ordinal));
    }

    [Fact]
    public void A_different_seed_gives_a_different_score()
    {
        var scores = Enumerable.Range(1, 5).Select(seed => Play(Busy, DayRules.Default, (ulong)seed).Score).ToList();

        Assert.True(scores.Select(score => score.ArrivalOnTimeRate).Distinct().Count() > 1);
    }

    [Fact]
    public void The_calm_prototype_day_earns_every_fee()
    {
        var schedule = SampleSchedules.Prototype();

        var score = Play(schedule, DayRules.Calm, seed: 1).Score;

        Assert.Equal(schedule.Flights.Count, score.FlightCount);
        Assert.Equal(FeesOfEveryFlight(schedule), score.Revenue);
        Assert.DoesNotContain(score.Problems, problem => problem is Diverted);
    }

    [Fact]
    public void The_result_carries_the_outcome_of_every_flight()
    {
        var result = Play(Busy, DayRules.Default, seed: 3);

        Assert.Equal(Busy.Flights.Count, result.Outcomes.Count);
        Assert.Equal(Busy.Flights.Count, result.Score.FlightCount);
    }

    [Fact]
    public void The_result_score_is_the_score_of_its_own_outcomes()
    {
        var result = Play(Busy, DayRules.Default, seed: 3);

        var rescored = DayScoring.Score(Busy, result.Outcomes, ScoringRules.Default);

        Assert.Equal(rescored.Revenue, result.Score.Revenue);
        Assert.True(rescored.Problems.Select(Describe).SequenceEqual(result.Score.Problems.Select(Describe), StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(1UL, false)]
    [InlineData(2UL, false)]
    [InlineData(3UL, false)]
    [InlineData(1UL, true)]
    [InlineData(2UL, true)]
    [InlineData(3UL, true)]
    public void The_problems_are_exactly_the_late_and_diverted_flights(ulong seed, bool overloaded)
    {
        var result = Play(Busy, overloaded ? _overloaded : DayRules.Default, seed);
        var threshold = ScoringRules.Default.OnTimeThreshold;

        var expected = result.Outcomes
            .SelectMany(outcome => outcome.Status == FlightStatus.Diverted
                ? [$"diverted|{outcome.Flight.Value}"]
                : ExpectedLate(outcome, threshold))
            .Order(StringComparer.Ordinal)
            .ToList();

        var actual = result.Score.Problems
            .Select(problem => problem switch
            {
                LateArrival => $"late-arrival|{problem.Flight.Value}",
                LateDeparture => $"late-departure|{problem.Flight.Value}",
                _ => $"diverted|{problem.Flight.Value}",
            })
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void The_busy_days_really_include_every_kind_of_problem()
    {
        var problems = Enumerable.Range(1, 3)
            .SelectMany(seed => Play(Busy, DayRules.Default, (ulong)seed).Score.Problems)
            .Concat(Enumerable.Range(1, 3).SelectMany(seed => Play(Busy, _overloaded, (ulong)seed).Score.Problems))
            .ToList();

        Assert.Contains(problems, problem => problem is LateArrival);
        Assert.Contains(problems, problem => problem is LateDeparture);
        Assert.Contains(problems, problem => problem is Diverted);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Revenue_plus_the_revenue_lost_to_diversions_is_every_fee_of_the_schedule(ulong seed)
    {
        var score = Play(Busy, _overloaded, seed).Score;

        var lost = Money.Sum(score.Problems.OfType<Diverted>().Select(problem => problem.LostRevenue));

        Assert.True(score.Problems.OfType<Diverted>().Any());
        Assert.Equal(FeesOfEveryFlight(Busy), score.Revenue.Plus(lost));
    }

    private static IEnumerable<string> ExpectedLate(FlightOutcome outcome, SimulationTime threshold)
    {
        if (outcome.ArrivalDelay >= threshold)
        {
            yield return $"late-arrival|{outcome.Flight.Value}";
        }

        if (outcome.DepartureDelay >= threshold)
        {
            yield return $"late-departure|{outcome.Flight.Value}";
        }
    }
}
