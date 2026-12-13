using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FlightProblemTextTests
{
    private static readonly FlightId _seven = new(7);

    private static SimulationTime Minutes(double minutes) => SimulationTime.FromSeconds(minutes * 60);

    private static DelaySegment Segment(DelayCause cause, double minutes) => new(cause, Minutes(minutes));

    [Fact]
    public void A_late_arrival_gives_the_minutes_and_its_largest_cause()
    {
        var problem = new LateArrival(
            _seven,
            Minutes(23),
            [Segment(DelayCause.InboundLate, 5), Segment(DelayCause.AirborneHolding, 18)]);

        Assert.Equal("Flight 7 arrived 23 min late: airborne holding", FlightProblemText.Describe(problem));
    }

    [Fact]
    public void A_late_departure_gives_the_minutes_and_its_largest_cause()
    {
        var problem = new LateDeparture(_seven, Minutes(18), [Segment(DelayCause.TurnaroundOverrun, 18)]);

        Assert.Equal("Flight 7 left 18 min late: slow turnaround", FlightProblemText.Describe(problem));
    }

    [Fact]
    public void A_diverted_flight_gives_the_revenue_it_lost_and_its_largest_cause()
    {
        var problem = new Diverted(_seven, new Money(1_234_500), [Segment(DelayCause.AirborneHolding, 30)]);

        Assert.Equal("Flight 7 diverted, $12,345 lost: airborne holding", FlightProblemText.Describe(problem));
    }

    [Fact]
    public void A_problem_without_a_named_cause_leaves_the_cause_out()
    {
        var problem = new LateDeparture(_seven, Minutes(20), []);

        Assert.Equal("Flight 7 left 20 min late", FlightProblemText.Describe(problem));
    }

    [Fact]
    public void Minutes_are_rounded_to_the_nearest_whole_minute()
    {
        var problem = new LateArrival(_seven, Minutes(22.6), []);

        Assert.Equal("Flight 7 arrived 23 min late", FlightProblemText.Describe(problem));
    }

    [Theory]
    [InlineData(DelayCause.InboundLate, "inbound flight late")]
    [InlineData(DelayCause.AirborneHolding, "airborne holding")]
    [InlineData(DelayCause.GateWait, "waiting for a gate")]
    [InlineData(DelayCause.Reactionary, "late aircraft from an earlier flight")]
    [InlineData(DelayCause.TurnaroundOverrun, "slow turnaround")]
    [InlineData(DelayCause.RunwayQueue, "runway queue")]
    public void Every_delay_cause_has_a_plain_name(DelayCause cause, string expected)
    {
        Assert.Equal(expected, FlightProblemText.NameOf(cause));
    }

    [Fact]
    public void Every_delay_cause_the_simulation_can_record_has_a_name()
    {
        foreach (var cause in Enum.GetValues<DelayCause>())
        {
            Assert.False(string.IsNullOrWhiteSpace(FlightProblemText.NameOf(cause)));
        }
    }
}
