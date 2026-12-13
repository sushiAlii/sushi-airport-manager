using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DayGridlockTests
{
    private static readonly SimulationTime _scheduledArrival = SimulationTime.FromSeconds(6 * 3_600);
    private static readonly SimulationTime _scheduledDeparture = SimulationTime.FromSeconds(9 * 3_600);

    private static Schedule ScheduleOf(int flightCount) =>
        Schedule.Create(
            Enumerable.Range(1, flightCount).Select(number => new Flight(
                new FlightId(number),
                new AirlineId(1),
                AircraftSizeClass.Medium,
                new GateId(number),
                _scheduledArrival,
                _scheduledDeparture)),
            TestAirfields.ManyGates(Math.Max(12, flightCount))).Value;

    private static FlightOutcome OnTime(int id) =>
        new(
            new FlightId(id),
            FlightStatus.Departed,
            new GateId(id),
            new GateId(id),
            _scheduledArrival,
            _scheduledDeparture,
            Landing: _scheduledArrival.Minus(SimulationTime.FromSeconds(300)),
            InBlock: _scheduledArrival,
            OffBlock: _scheduledDeparture,
            Takeoff: _scheduledDeparture.Plus(SimulationTime.FromSeconds(180)),
            [],
            ArrivalRequested: _scheduledArrival.Minus(SimulationTime.FromSeconds(300)),
            StandReached: _scheduledArrival,
            GateAssigned: _scheduledArrival,
            DepartureRequested: _scheduledDeparture.Plus(SimulationTime.FromSeconds(60)),
            DivertedAt: null);

    private static FlightOutcome Diverted(int id) =>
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
            [],
            ArrivalRequested: _scheduledArrival.Minus(SimulationTime.FromSeconds(300)),
            StandReached: null,
            GateAssigned: null,
            DepartureRequested: null,
            DivertedAt: _scheduledArrival.Plus(SimulationTime.FromSeconds(1_500)));

    private static DayScore Score(int flights, int diverted, ScoringRules? rules = null)
    {
        var outcomes = Enumerable.Range(1, flights)
            .Select(id => id <= diverted ? Diverted(id) : OnTime(id))
            .ToList();

        return DayScoring.Score(ScheduleOf(flights), outcomes, rules ?? ScoringRules.Default);
    }

    [Fact]
    public void One_diverted_flight_in_five_is_gridlock() =>
        Assert.True(Score(flights: 5, diverted: 1).Gridlocked);

    [Fact]
    public void One_diverted_flight_in_six_is_not_gridlock() =>
        Assert.False(Score(flights: 6, diverted: 1).Gridlocked);

    [Fact]
    public void A_day_where_everything_diverts_is_gridlock() =>
        Assert.True(Score(flights: 4, diverted: 4).Gridlocked);

    [Fact]
    public void A_day_with_no_diversions_is_not_gridlock() =>
        Assert.False(Score(flights: 5, diverted: 0).Gridlocked);

    [Fact]
    public void A_day_with_no_flights_is_not_gridlock() =>
        Assert.False(Score(flights: 0, diverted: 0).Gridlocked);

    [Fact]
    public void The_score_counts_the_diverted_flights() =>
        Assert.Equal(3, Score(flights: 10, diverted: 3).DivertedFlights);

    [Fact]
    public void A_different_limit_moves_the_gridlock_line()
    {
        var strict = ScoringRules.Default with { GridlockShare = 0.10 };
        var lenient = ScoringRules.Default with { GridlockShare = 0.50 };

        Assert.True(Score(flights: 10, diverted: 1, strict).Gridlocked);
        Assert.False(Score(flights: 10, diverted: 4, lenient).Gridlocked);
        Assert.True(Score(flights: 10, diverted: 5, lenient).Gridlocked);
    }

    [Fact]
    public void A_gridlock_share_of_zero_does_not_make_a_day_without_diversions_gridlock() =>
        Assert.False(Score(flights: 5, diverted: 0, ScoringRules.Default with { GridlockShare = 0 }).Gridlocked);

    [Fact]
    public void A_share_that_is_not_exact_in_floating_point_still_gridlocks_on_the_line() =>
        Assert.True(Score(flights: 25, diverted: 7, ScoringRules.Default with { GridlockShare = 0.28 }).Gridlocked);

    [Fact]
    public void The_default_gridlock_limit_is_twenty_percent() =>
        Assert.Equal(0.20, ScoringRules.Default.GridlockShare);
}
