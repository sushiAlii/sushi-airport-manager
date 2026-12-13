using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DayScoringTests
{
    private static readonly SimulationTime _scheduledArrival = Minutes(6 * 60);
    private static readonly SimulationTime _scheduledDeparture = Minutes(9 * 60);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime Minutes(double minutes) => Seconds(minutes * 60);

    private static Schedule ScheduleOf(params (int Id, AircraftSizeClass Size)[] flights) =>
        Schedule.Create(
            flights.Select(flight => new Flight(
                new FlightId(flight.Id),
                new AirlineId(1),
                flight.Size,
                new GateId(flight.Id),
                _scheduledArrival,
                _scheduledDeparture)),
            SampleAirfields.Prototype()).Value;

    private static FlightOutcome Completed(
        int id,
        double arrivalLateSeconds,
        double departureLateSeconds,
        params DelaySegment[] delays) =>
        new(
            new FlightId(id),
            FlightStatus.Departed,
            new GateId(id),
            new GateId(id),
            _scheduledArrival,
            _scheduledDeparture,
            Landing: _scheduledArrival.Minus(Minutes(5)),
            InBlock: _scheduledArrival.Plus(Seconds(arrivalLateSeconds)),
            OffBlock: _scheduledDeparture.Plus(Seconds(departureLateSeconds)),
            Takeoff: _scheduledDeparture.Plus(Seconds(departureLateSeconds)).Plus(Minutes(3)),
            delays,
            ArrivalRequested: _scheduledArrival.Minus(Minutes(5)),
            StandReached: _scheduledArrival.Plus(Seconds(arrivalLateSeconds)),
            GateAssigned: _scheduledArrival.Plus(Seconds(arrivalLateSeconds)),
            DepartureRequested: _scheduledDeparture.Plus(Seconds(departureLateSeconds)).Plus(Minutes(1)),
            DivertedAt: null);

    private static FlightOutcome Diverted(int id, params DelaySegment[] delays) =>
        new(
            new FlightId(id),
            FlightStatus.Diverted,
            new GateId(id),
            null,
            _scheduledArrival,
            _scheduledDeparture,
            Landing: null,
            InBlock: null,
            OffBlock: null,
            Takeoff: null,
            delays,
            ArrivalRequested: _scheduledArrival.Minus(Minutes(5)),
            StandReached: null,
            GateAssigned: null,
            DepartureRequested: null,
            DivertedAt: _scheduledArrival.Plus(Minutes(25)));

    private static FlightOutcome Unfinished(int id) =>
        Completed(id, 0, 0) with { Status = FlightStatus.AtGate, OffBlock = null, Takeoff = null };

    private static DayScore Score(Schedule schedule, params FlightOutcome[] outcomes) =>
        DayScoring.Score(schedule, outcomes, ScoringRules.Default);

    private static Schedule OneMedium => ScheduleOf((1, AircraftSizeClass.Medium));

    [Theory]
    [InlineData(-300, true)]
    [InlineData(0, true)]
    [InlineData(899, true)]
    [InlineData(900, false)]
    [InlineData(3_600, false)]
    public void An_arrival_is_on_time_until_it_is_fifteen_minutes_late(double lateSeconds, bool onTime)
    {
        var score = Score(OneMedium, Completed(1, lateSeconds, 0));

        Assert.Equal(onTime ? 1 : 0, score.ArrivalsOnTime);
        Assert.Equal(onTime, !score.Problems.OfType<LateArrival>().Any());
    }

    [Theory]
    [InlineData(-300, true)]
    [InlineData(0, true)]
    [InlineData(899, true)]
    [InlineData(900, false)]
    [InlineData(3_600, false)]
    public void A_departure_is_on_time_until_it_is_fifteen_minutes_late(double lateSeconds, bool onTime)
    {
        var score = Score(OneMedium, Completed(1, 0, lateSeconds));

        Assert.Equal(onTime ? 1 : 0, score.DeparturesOnTime);
        Assert.Equal(onTime, !score.Problems.OfType<LateDeparture>().Any());
    }

    [Fact]
    public void A_late_arrival_names_only_the_arrival_causes_and_its_largest()
    {
        var delays = new[]
        {
            new DelaySegment(DelayCause.InboundLate, Minutes(10)),
            new DelaySegment(DelayCause.AirborneHolding, Minutes(12)),
            new DelaySegment(DelayCause.GateWait, Minutes(1)),
            new DelaySegment(DelayCause.Reactionary, Minutes(3)),
            new DelaySegment(DelayCause.RunwayQueue, Minutes(2)),
        };

        var score = Score(OneMedium, Completed(1, 23 * 60, 0, delays));

        var problem = Assert.IsType<LateArrival>(Assert.Single(score.Problems));
        Assert.Equal(new FlightId(1), problem.Flight);
        Assert.Equal(Minutes(23), problem.Delay);
        Assert.Equal(delays[..3], problem.Causes);
        Assert.Equal(DelayCause.AirborneHolding, problem.MainCause);
    }

    [Fact]
    public void A_late_departure_names_only_the_departure_causes_and_its_largest()
    {
        var delays = new[]
        {
            new DelaySegment(DelayCause.InboundLate, Minutes(2)),
            new DelaySegment(DelayCause.Reactionary, Minutes(5)),
            new DelaySegment(DelayCause.TurnaroundOverrun, Minutes(20)),
            new DelaySegment(DelayCause.RunwayQueue, Minutes(4)),
        };

        var score = Score(OneMedium, Completed(1, 2 * 60, 25 * 60, delays));

        var problem = Assert.IsType<LateDeparture>(Assert.Single(score.Problems));
        Assert.Equal(Minutes(25), problem.Delay);
        Assert.Equal(delays[1..3], problem.Causes);
        Assert.Equal(DelayCause.TurnaroundOverrun, problem.MainCause);
    }

    [Fact]
    public void A_flight_late_both_ways_reports_the_arrival_then_the_departure()
    {
        var score = Score(OneMedium, Completed(1, 20 * 60, 20 * 60));

        Assert.Collection(
            score.Problems,
            problem => Assert.IsType<LateArrival>(problem),
            problem => Assert.IsType<LateDeparture>(problem));
    }

    [Fact]
    public void Each_problem_counts_how_many_of_a_flights_two_on_time_checks_it_spoils()
    {
        var flight = new FlightId(1);

        Assert.Equal(1, new LateArrival(flight, Minutes(20), []).LateEvents);
        Assert.Equal(1, new LateDeparture(flight, Minutes(20), []).LateEvents);
        Assert.Equal(2, new Scoring.Diverted(flight, Money.Zero, []).LateEvents);
    }

    [Fact]
    public void A_late_flight_with_no_named_cause_has_no_main_cause()
    {
        var score = Score(OneMedium, Completed(1, 20 * 60, 0));

        Assert.Null(Assert.Single(score.Problems).MainCause);
    }

    [Fact]
    public void On_time_flights_produce_no_problems() =>
        Assert.Empty(Score(OneMedium, Completed(1, 60, 60)).Problems);

    [Fact]
    public void A_diverted_flight_earns_nothing_and_reports_its_lost_revenue()
    {
        var delays = new[]
        {
            new DelaySegment(DelayCause.InboundLate, Minutes(10)),
            new DelaySegment(DelayCause.AirborneHolding, Minutes(30)),
        };
        var fees = ScoringRules.Default.Fees;

        var score = Score(OneMedium, Diverted(1, delays));

        var problem = Assert.IsType<Scoring.Diverted>(Assert.Single(score.Problems));
        Assert.Equal(fees.LandingFeeFor(AircraftSizeClass.Medium).Plus(fees.PassengerRevenueFor(AircraftSizeClass.Medium)), problem.LostRevenue);
        Assert.Equal(DelayCause.AirborneHolding, problem.MainCause);
        Assert.Equal(Money.Zero, score.Revenue);
        Assert.Equal(0, score.Passengers);
    }

    [Fact]
    public void A_diverted_flight_is_late_on_both_rates()
    {
        var score = Score(OneMedium, Diverted(1));

        Assert.Equal(0, score.ArrivalsOnTime);
        Assert.Equal(0, score.DeparturesOnTime);
        Assert.Equal(0.0, score.ArrivalOnTimeRate);
        Assert.Equal(0.0, score.DepartureOnTimeRate);
    }

    [Fact]
    public void Revenue_is_the_landing_and_passenger_fees_of_the_flights_that_earned_them()
    {
        var fees = ScoringRules.Default.Fees;
        var schedule = ScheduleOf((1, AircraftSizeClass.Medium), (2, AircraftSizeClass.Medium), (3, AircraftSizeClass.Heavy));

        var score = Score(schedule, Completed(1, 0, 0), Diverted(2), Completed(3, 0, 0));

        Assert.Equal(
            fees.LandingFeeFor(AircraftSizeClass.Medium).Plus(fees.LandingFeeFor(AircraftSizeClass.Heavy)),
            score.LandingRevenue);
        Assert.Equal(
            fees.PassengerRevenueFor(AircraftSizeClass.Medium).Plus(fees.PassengerRevenueFor(AircraftSizeClass.Heavy)),
            score.PassengerRevenue);
        Assert.Equal(score.LandingRevenue.Plus(score.PassengerRevenue), score.Revenue);
        Assert.Equal(fees.PassengersFor(AircraftSizeClass.Medium) + fees.PassengersFor(AircraftSizeClass.Heavy), score.Passengers);
    }

    [Fact]
    public void Rates_are_the_share_of_all_flights_that_were_on_time()
    {
        var schedule = ScheduleOf((1, AircraftSizeClass.Medium), (2, AircraftSizeClass.Medium), (3, AircraftSizeClass.Medium));

        var score = Score(schedule, Completed(1, 0, 0), Completed(2, 0, 20 * 60), Completed(3, 20 * 60, 20 * 60));

        Assert.Equal(3, score.FlightCount);
        Assert.Equal(2 / 3.0, score.ArrivalOnTimeRate);
        Assert.Equal(1 / 3.0, score.DepartureOnTimeRate);
    }

    [Fact]
    public void A_day_with_no_flights_is_perfectly_on_time_and_earns_nothing()
    {
        var score = Score(ScheduleOf());

        Assert.Equal(0, score.FlightCount);
        Assert.Equal(1.0, score.ArrivalOnTimeRate);
        Assert.Equal(1.0, score.DepartureOnTimeRate);
        Assert.Equal(Money.Zero, score.Revenue);
        Assert.Empty(score.Problems);
    }

    [Fact]
    public void A_flight_still_in_progress_cannot_be_scored() =>
        Assert.Throws<InvalidOperationException>(() => Score(OneMedium, Unfinished(1)));

    [Fact]
    public void A_departed_flight_missing_a_milestone_cannot_be_scored()
    {
        var missingInBlock = Completed(1, 0, 0) with { InBlock = null };
        var missingOffBlock = Completed(1, 0, 0) with { OffBlock = null };
        var missingTakeoff = Completed(1, 0, 0) with { Takeoff = null };

        Assert.All(
            new[] { missingInBlock, missingOffBlock, missingTakeoff },
            outcome => Assert.Throws<InvalidOperationException>(() => Score(OneMedium, outcome)));
    }

    [Fact]
    public void An_outcome_for_a_flight_outside_the_schedule_cannot_be_scored()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Score(OneMedium, Completed(2, 0, 0)));

        Assert.Contains("match the schedule", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_scheduled_flight_with_no_outcome_cannot_be_scored()
    {
        var schedule = ScheduleOf((1, AircraftSizeClass.Medium), (2, AircraftSizeClass.Medium));

        var error = Assert.Throws<InvalidOperationException>(() => Score(schedule, Completed(1, 0, 0)));

        Assert.Contains("match the schedule", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_duplicated_outcome_cannot_be_scored()
    {
        var schedule = ScheduleOf((1, AircraftSizeClass.Medium), (2, AircraftSizeClass.Medium));

        Assert.Throws<InvalidOperationException>(() => Score(schedule, Completed(1, 0, 0), Completed(1, 0, 0)));
    }
}
