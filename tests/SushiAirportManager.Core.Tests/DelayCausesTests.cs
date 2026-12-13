using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Tests;

public sealed class DelayCausesTests
{
    private static readonly DelayCause[] _arrival = [DelayCause.InboundLate, DelayCause.AirborneHolding, DelayCause.GateWait];
    private static readonly DelayCause[] _departure = [DelayCause.Reactionary, DelayCause.TurnaroundOverrun];

    private static List<FlightOutcome> BusyOutcomes()
    {
        var outcomes = new List<FlightOutcome>();

        foreach (var seed in new ulong[] { 1, 2, 3 })
        {
            var day = new DaySimulation(TestSchedules.Busy(seed, 90, 3), DayRules.Default, seed);
            day.RunToEnd();
            outcomes.AddRange(day.Outcomes);
        }

        return outcomes;
    }

    [Fact]
    public void Arrival_causes_are_only_the_causes_that_delay_an_arrival()
    {
        var outcomes = BusyOutcomes();

        Assert.All(outcomes, outcome => Assert.All(DelayCauses.OfArrival(outcome), segment => Assert.Contains(segment.Cause, _arrival)));
    }

    [Fact]
    public void Departure_causes_are_only_the_causes_that_delay_a_departure()
    {
        var outcomes = BusyOutcomes();

        Assert.All(outcomes, outcome => Assert.All(DelayCauses.OfDeparture(outcome), segment => Assert.Contains(segment.Cause, _departure)));
    }

    [Fact]
    public void The_runway_queue_is_blamed_for_neither_an_arrival_nor_a_departure_delay()
    {
        var outcomes = BusyOutcomes();

        Assert.Contains(outcomes, outcome => outcome.Delays.Any(segment => segment.Cause == DelayCause.RunwayQueue));
        Assert.All(outcomes, outcome => Assert.DoesNotContain(DelayCauses.OfArrival(outcome), segment => segment.Cause == DelayCause.RunwayQueue));
        Assert.All(outcomes, outcome => Assert.DoesNotContain(DelayCauses.OfDeparture(outcome), segment => segment.Cause == DelayCause.RunwayQueue));
    }

    [Fact]
    public void Every_cause_of_a_flight_lands_in_one_list_or_is_the_runway_queue()
    {
        var outcomes = BusyOutcomes();

        Assert.All(
            outcomes,
            outcome => Assert.Equal(
                outcome.Delays.Count(segment => segment.Cause != DelayCause.RunwayQueue),
                DelayCauses.OfArrival(outcome).Count + DelayCauses.OfDeparture(outcome).Count));
    }

    [Fact]
    public void Causes_keep_the_order_the_flight_recorded_them_in()
    {
        var outcomes = BusyOutcomes();

        Assert.All(
            outcomes,
            outcome => Assert.Equal(
                outcome.Delays.Where(segment => _arrival.Contains(segment.Cause)).ToList(),
                DelayCauses.OfArrival(outcome)));
    }
}
