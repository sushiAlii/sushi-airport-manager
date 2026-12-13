using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DayDeterminismTests
{
    private static readonly AircraftSizeClass[] _allClasses = Enum.GetValues<AircraftSizeClass>();

    private static Schedule BusySchedule(ulong seed, int flightCount)
    {
        var random = new SeededRandom(seed);
        var schedule = Schedule.Create([], TestAirfields.ManyGates(12)).Value;

        foreach (var number in Enumerable.Range(1, flightCount))
        {
            var size = _allClasses[random.NextInt(_allClasses.Length)];
            var arrival = SimulationTime.FromSeconds(6 * 3_600 + random.NextInt(12 * 3_600));
            var departure = arrival.Plus(Turnaround.MinimumFor(size)).Plus(SimulationTime.FromSeconds(random.NextInt(1_800)));

            foreach (var gate in Enumerable.Range(1, 12))
            {
                var candidate = new Flight(new FlightId(number), new AirlineId(1), size, new GateId(gate), arrival, departure);
                var placed = schedule.WithFlight(candidate);

                if (placed.IsSuccess)
                {
                    schedule = placed.Value;
                    break;
                }
            }
        }

        return schedule;
    }

    private static IReadOnlyList<FlightOutcome> PlayDay(Schedule schedule, DayRules rules, ulong seed)
    {
        var day = new DaySimulation(schedule, rules, seed);
        day.RunToEnd();
        return day.Outcomes;
    }

    private static string Describe(FlightOutcome outcome) =>
        string.Join(
            "|",
            outcome.Flight.Value,
            outcome.Status,
            outcome.ActualGate?.Value,
            outcome.Landing?.Milliseconds,
            outcome.InBlock?.Milliseconds,
            outcome.OffBlock?.Milliseconds,
            outcome.Takeoff?.Milliseconds,
            string.Join(",", outcome.Delays.Select(delay => $"{delay.Cause}:{delay.Duration.Milliseconds}")));

    private static SimulationTime DelayOf(FlightOutcome outcome, params DelayCause[] causes) =>
        SimulationTime.FromSeconds(
            outcome.Delays.Where(delay => causes.Contains(delay.Cause)).Sum(delay => delay.Duration.TotalSeconds));

    [Fact]
    public void The_busy_schedule_is_big_enough_to_be_interesting()
    {
        Assert.True(BusySchedule(seed: 5, flightCount: 70).Flights.Count >= 50);
    }

    [Fact]
    public void The_busy_day_really_exercises_reassignment_and_knock_on_delay()
    {
        var outcomes = Enumerable
            .Range(1, 3)
            .SelectMany(seed => PlayDay(BusySchedule(seed: 5, flightCount: 70), DayRules.Default, (ulong)seed))
            .ToList();

        Assert.Contains(outcomes, outcome => outcome.ActualGate != outcome.PlannedGate && outcome.ActualGate is not null);
        Assert.Contains(outcomes, outcome => outcome.Delays.Any(delay => delay.Cause == DelayCause.Reactionary));
        Assert.Contains(outcomes, outcome => outcome.Delays.Any(delay => delay.Cause == DelayCause.RunwayQueue));
    }

    [Fact]
    public void The_same_seed_plays_out_the_same_day()
    {
        var schedule = BusySchedule(seed: 5, flightCount: 70);

        var first = PlayDay(schedule, DayRules.Default, seed: 99).Select(Describe);
        var second = PlayDay(schedule, DayRules.Default, seed: 99).Select(Describe);

        Assert.True(first.SequenceEqual(second, StringComparer.Ordinal));
    }

    [Fact]
    public void A_different_seed_plays_out_a_different_day()
    {
        var schedule = BusySchedule(seed: 5, flightCount: 70);

        var first = PlayDay(schedule, DayRules.Default, seed: 1).Select(Describe);
        var second = PlayDay(schedule, DayRules.Default, seed: 2).Select(Describe);

        Assert.False(first.SequenceEqual(second, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Every_flight_ends_the_day_departed_or_diverted(ulong seed)
    {
        var outcomes = PlayDay(BusySchedule(seed: 5, flightCount: 70), DayRules.Default, seed);

        Assert.All(outcomes, outcome => Assert.Contains(outcome.Status, new[] { FlightStatus.Departed, FlightStatus.Diverted }));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void A_departed_flights_milestones_come_in_order_and_never_early(ulong seed)
    {
        var departed = PlayDay(BusySchedule(seed: 5, flightCount: 70), DayRules.Default, seed)
            .Where(outcome => outcome.Status == FlightStatus.Departed)
            .ToList();

        Assert.NotEmpty(departed);

        foreach (var outcome in departed)
        {
            Assert.True(outcome.Landing <= outcome.InBlock, $"flight {outcome.Flight.Value} landing after in-block");
            Assert.True(outcome.InBlock >= outcome.ScheduledArrival, $"flight {outcome.Flight.Value} in-block early");
            Assert.True(outcome.InBlock <= outcome.OffBlock, $"flight {outcome.Flight.Value} off-block before in-block");
            Assert.True(outcome.OffBlock >= outcome.ScheduledDeparture, $"flight {outcome.Flight.Value} pushed back early");
            Assert.True(outcome.OffBlock <= outcome.Takeoff, $"flight {outcome.Flight.Value} took off before pushback");
        }
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Reactionary_delay_and_turnaround_overrun_add_up_to_the_departure_delay(ulong seed)
    {
        var departed = PlayDay(BusySchedule(seed: 5, flightCount: 70), DayRules.Default, seed)
            .Where(outcome => outcome.Status == FlightStatus.Departed);

        Assert.All(
            departed,
            outcome => Assert.Equal(
                outcome.DepartureDelay!.Value.Milliseconds,
                DelayOf(outcome, DelayCause.Reactionary, DelayCause.TurnaroundOverrun).Milliseconds));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void No_gate_holds_two_aircraft_at_once(ulong seed)
    {
        var occupants = PlayDay(BusySchedule(seed: 5, flightCount: 70), DayRules.Default, seed)
            .Where(outcome => outcome.ActualGate is not null && outcome.OffBlock is not null)
            .GroupBy(outcome => outcome.ActualGate);

        foreach (var gate in occupants)
        {
            var ordered = gate.OrderBy(outcome => outcome.InBlock).ToList();

            foreach (var (previous, next) in ordered.Zip(ordered.Skip(1)))
            {
                Assert.True(
                    next.InBlock >= previous.OffBlock!.Value.Plus(Schedule.GateReleaseBuffer),
                    $"flights {previous.Flight.Value} and {next.Flight.Value} overlap at gate {gate.Key!.Value.Value}");
            }
        }
    }

    [Fact]
    public void Default_rules_cost_more_departure_delay_than_calm_ones()
    {
        var schedule = BusySchedule(seed: 5, flightCount: 70);

        var total = (IEnumerable<FlightOutcome> outcomes) =>
            outcomes.Sum(outcome => outcome.DepartureDelay?.TotalSeconds ?? 0);

        Assert.True(total(PlayDay(schedule, DayRules.Default, seed: 1)) > total(PlayDay(schedule, DayRules.Calm, seed: 1)));
    }
}
