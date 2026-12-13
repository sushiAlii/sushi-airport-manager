using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FlightMilestoneTests
{
    private static readonly FlightId _lone = new(1);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static DaySimulation LoneDay()
    {
        var flight = new Flight(_lone, new AirlineId(1), AircraftSizeClass.Medium, new GateId(1), Seconds(6 * 3_600), Seconds(7 * 3_600));

        return new DaySimulation(Schedule.Create([flight], SampleAirfields.Prototype()).Value, DayRules.Calm, seed: 1);
    }

    private static DaySimulation SimultaneousArrivals(int count)
    {
        var flights = Enumerable
            .Range(1, count)
            .Select(number => new Flight(
                new FlightId(number),
                new AirlineId(1),
                AircraftSizeClass.Medium,
                new GateId(number),
                Seconds(6 * 3_600),
                Seconds(7 * 3_600)));

        return new DaySimulation(Schedule.Create(flights, TestAirfields.ManyGates(count)).Value, DayRules.Calm, seed: 1);
    }

    [Fact]
    public void A_new_simulation_has_no_milestones()
    {
        Assert.Empty(LoneDay().Milestones);
    }

    [Fact]
    public void A_lone_flight_records_its_four_milestones_in_order()
    {
        var day = LoneDay();

        day.RunToEnd();

        Assert.Equal(
            [
                new FlightMilestone(_lone, MilestoneKind.Landed, Seconds(21_490)),
                new FlightMilestone(_lone, MilestoneKind.InBlock, Seconds(21_600)),
                new FlightMilestone(_lone, MilestoneKind.OffBlock, Seconds(25_200)),
                new FlightMilestone(_lone, MilestoneKind.TookOff, Seconds(25_255)),
            ],
            day.Milestones);
    }

    [Theory]
    [InlineData(21_489, 0)]
    [InlineData(21_490, 1)]
    [InlineData(21_599, 1)]
    [InlineData(21_600, 2)]
    [InlineData(25_199, 2)]
    [InlineData(25_200, 3)]
    [InlineData(25_254, 3)]
    [InlineData(25_255, 4)]
    public void A_milestone_appears_only_once_it_has_happened(int seconds, int expectedCount)
    {
        var day = LoneDay();

        day.RunUntil(Seconds(seconds));

        Assert.Equal(expectedCount, day.Milestones.Count);
    }

    [Fact]
    public void Running_in_small_steps_records_the_same_milestones_as_running_to_the_end()
    {
        var steps = LoneDay();
        var once = LoneDay();

        for (var time = 0; time <= 30_000; time += 7)
        {
            steps.RunUntil(Seconds(time));
        }

        once.RunToEnd();

        Assert.Equal(once.Milestones, steps.Milestones);
    }

    [Fact]
    public void A_diverted_flight_records_one_diversion_and_nothing_else()
    {
        var day = SimultaneousArrivals(25);

        day.RunToEnd();

        var trail = day.Milestones.Where(milestone => milestone.Flight == new FlightId(25)).ToList();
        Assert.Equal([new FlightMilestone(new FlightId(25), MilestoneKind.Diverted, Seconds((6 * 3_600) - 115 + (30 * 60)))], trail);
    }

    [Fact]
    public void Milestones_over_a_busy_day_are_in_time_order()
    {
        var day = new DaySimulation(TestSchedules.Busy(7, 70, airlines: 3), DayRules.Default, seed: 3);

        day.RunToEnd();

        Assert.Equal(day.Milestones.OrderBy(milestone => milestone.At.Milliseconds), day.Milestones);
    }

    [Fact]
    public void Every_flight_over_a_busy_day_leaves_the_trail_its_outcome_describes()
    {
        var day = new DaySimulation(TestSchedules.Busy(7, 70, airlines: 3), DayRules.Default, seed: 3);

        day.RunToEnd();

        foreach (var outcome in day.Outcomes)
        {
            var trail = day.Milestones.Where(milestone => milestone.Flight == outcome.Flight).ToList();

            Assert.Equal(ExpectedTrail(outcome), trail);
        }
    }

    [Fact]
    public void A_scheduled_flight_has_no_milestones_yet()
    {
        var day = LoneDay();

        day.RunUntil(Seconds(100));

        Assert.Empty(day.Milestones);
    }

    private static List<FlightMilestone> ExpectedTrail(FlightOutcome outcome) =>
        outcome.Status switch
        {
            FlightStatus.Departed =>
            [
                new FlightMilestone(outcome.Flight, MilestoneKind.Landed, outcome.Landing!.Value),
                new FlightMilestone(outcome.Flight, MilestoneKind.InBlock, outcome.InBlock!.Value),
                new FlightMilestone(outcome.Flight, MilestoneKind.OffBlock, outcome.OffBlock!.Value),
                new FlightMilestone(outcome.Flight, MilestoneKind.TookOff, outcome.Takeoff!.Value),
            ],
            FlightStatus.Diverted => [new FlightMilestone(outcome.Flight, MilestoneKind.Diverted, outcome.DivertedAt!.Value)],
            _ => throw new InvalidOperationException($"Flight {outcome.Flight.Value} did not finish."),
        };
}
