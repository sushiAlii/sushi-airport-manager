using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DiversionTests
{
    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime Minutes(double minutes) => Seconds(minutes * 60);

    private static DaySimulation SimultaneousArrivals(int count, DayRules rules)
    {
        var airfield = TestAirfields.ManyGates(count);
        var flights = Enumerable
            .Range(1, count)
            .Select(number => new Flight(
                new FlightId(number),
                new AirlineId(1),
                AircraftSizeClass.Medium,
                new GateId(number),
                Minutes(6 * 60),
                Minutes(7 * 60)));

        return new DaySimulation(Schedule.Create(flights, airfield).Value, rules, seed: 1);
    }

    private static IEnumerable<FlightOutcome> With(DaySimulation day, FlightStatus status) =>
        day.Outcomes.Where(outcome => outcome.Status == status);

    [Fact]
    public void Arrivals_that_hold_past_the_fuel_limit_divert()
    {
        var day = SimultaneousArrivals(25, DayRules.Calm);

        day.RunToEnd();

        Assert.Equal(20, With(day, FlightStatus.Departed).Count());
        Assert.Equal([21, 22, 23, 24, 25], With(day, FlightStatus.Diverted).Select(outcome => outcome.Flight.Value));
    }

    [Fact]
    public void A_diverted_flight_never_takes_a_gate_or_a_runway_slot()
    {
        var day = SimultaneousArrivals(25, DayRules.Calm);

        day.RunToEnd();

        var diverted = With(day, FlightStatus.Diverted).ToList();
        Assert.All(diverted, outcome => Assert.Null(outcome.ActualGate));
        Assert.All(diverted, outcome => Assert.Null(outcome.Landing));
        Assert.All(diverted, outcome => Assert.Null(outcome.InBlock));
        Assert.All(diverted, outcome => Assert.Null(outcome.Takeoff));
        Assert.DoesNotContain(
            day.RunwayMovements,
            movement => diverted.Any(outcome => outcome.Flight == movement.Request.Flight));
    }

    [Fact]
    public void A_diverted_flight_records_the_time_it_held()
    {
        var day = SimultaneousArrivals(25, DayRules.Calm);

        day.RunToEnd();

        var diverted = With(day, FlightStatus.Diverted).First();
        Assert.Equal([new DelaySegment(DelayCause.AirborneHolding, Minutes(30))], diverted.Delays);
    }

    [Fact]
    public void The_last_flight_to_land_inside_the_limit_is_not_diverted()
    {
        var day = SimultaneousArrivals(25, DayRules.Calm);

        day.RunToEnd();

        var lastToLand = day.Outcomes.Single(outcome => outcome.Flight == new FlightId(20));
        Assert.Equal(FlightStatus.Departed, lastToLand.Status);
        Assert.Contains(new DelaySegment(DelayCause.AirborneHolding, Seconds(1_710)), lastToLand.Delays);
    }

    [Fact]
    public void No_flight_lands_after_holding_past_the_fuel_limit()
    {
        var day = SimultaneousArrivals(25, DayRules.Calm);

        day.RunToEnd();

        var longestHold = day.Outcomes
            .Where(outcome => outcome.Landing is not null)
            .SelectMany(outcome => outcome.Delays)
            .Where(delay => delay.Cause == DelayCause.AirborneHolding)
            .Max(delay => delay.Duration);
        Assert.True(longestHold <= DayRules.Calm.MaxHolding);
    }

    [Fact]
    public void The_fuel_limit_comes_from_the_day_rules()
    {
        var day = SimultaneousArrivals(10, DayRules.Calm with { MaxHolding = Minutes(10) });

        day.RunToEnd();

        Assert.Equal(7, With(day, FlightStatus.Departed).Count());
        Assert.Equal(3, With(day, FlightStatus.Diverted).Count());
    }

    [Fact]
    public void A_flight_shows_as_diverted_only_once_the_limit_is_reached()
    {
        var day = SimultaneousArrivals(25, DayRules.Calm);
        var requestedAt = Minutes(6 * 60).Minus(Seconds(115));

        day.RunUntil(requestedAt.Plus(Minutes(29)));
        var beforeLimit = day.Outcomes.Single(outcome => outcome.Flight == new FlightId(25)).Status;
        day.RunUntil(requestedAt.Plus(Minutes(31)));
        var afterLimit = day.Outcomes.Single(outcome => outcome.Flight == new FlightId(25)).Status;

        Assert.Equal(FlightStatus.Inbound, beforeLimit);
        Assert.Equal(FlightStatus.Diverted, afterLimit);
    }

    [Fact]
    public void A_busy_but_manageable_morning_diverts_nobody()
    {
        var day = SimultaneousArrivals(15, DayRules.Calm);

        day.RunToEnd();

        Assert.Empty(With(day, FlightStatus.Diverted));
        Assert.Equal(15, With(day, FlightStatus.Departed).Count());
    }
}
