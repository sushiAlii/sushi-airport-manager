using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DayReplayTests
{
    private static readonly GateId _gate1 = new(1);
    private static readonly GateId _gate2 = new(2);
    private static readonly GateId _gate3 = new(3);
    private static readonly GateId _gate4 = new(4);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime Minutes(double minutes) => Seconds(minutes * 60);

    private static SimulationTime At(int hour, int minute, double second = 0) =>
        Seconds((hour * 3_600) + (minute * 60) + second);

    private static TaxiNodeId Node(int value) => new(value);

    private static Flight Visit(int id, AircraftSizeClass size, GateId gate, SimulationTime arrival, SimulationTime departure) =>
        new(new FlightId(id), new AirlineId(1), size, gate, arrival, departure);

    private static Func<Flight, FlightLuck> LateBy(params (int Flight, double Minutes)[] lateness) =>
        flight => new FlightLuck(
            Minutes(lateness.Where(entry => entry.Flight == flight.Id.Value).Select(entry => entry.Minutes).FirstOrDefault()),
            Turnaround.MinimumFor(flight.Size));

    private static (DaySimulation Day, DayReplay Replay) Play(Func<Flight, FlightLuck> luckOf, params Flight[] flights)
    {
        var schedule = Schedule.Create(flights, SampleAirfields.Prototype()).Value;
        var day = new DaySimulation(schedule, DayRules.Calm, luckOf);
        day.RunToEnd();
        return (day, DayReplay.From(schedule, day.Outcomes, day.RunwayMovements));
    }

    private static FlightOutcome OutcomeOf(DaySimulation day, int flight) =>
        day.Outcomes.Single(outcome => outcome.Flight == new FlightId(flight));

    private static FlightMarker MarkerAt(DayReplay replay, SimulationTime time) => replay.At(time).Markers.Single();

    private static FlightMarker MarkerOf(ReplaySnapshot snapshot, int flight) =>
        snapshot.Markers.Single(marker => marker.Flight == new FlightId(flight));

    private static SimulationTime Midpoint(SimulationTime from, SimulationTime until) =>
        Seconds((from.TotalSeconds + until.TotalSeconds) / 2);

    private static (DaySimulation Day, DayReplay Replay) OnTimeVisit() =>
        Play(LateBy(), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

    [Fact]
    public void The_replay_runs_from_the_first_arrival_request_to_the_last_runway_exit()
    {
        var (day, replay) = OnTimeVisit();

        var departure = day.RunwayMovements.Single(movement => movement.Request.Kind == MovementKind.Departure);
        Assert.Equal(OutcomeOf(day, 1).ArrivalRequested, replay.Start);
        Assert.Equal(departure.Vacated, replay.End);
    }

    [Fact]
    public void Nothing_is_visible_before_the_replay_starts_or_once_it_has_ended()
    {
        var (_, replay) = OnTimeVisit();

        Assert.Empty(replay.At(replay.Start.Minus(Seconds(0.001))).Markers);
        Assert.Single(replay.At(replay.Start).Markers);
        Assert.Single(replay.At(replay.End.Minus(Seconds(0.001))).Markers);
        Assert.Empty(replay.At(replay.End).Markers);
    }

    [Fact]
    public void An_empty_day_has_an_empty_replay()
    {
        var replay = DayReplay.From(Schedule.Create([], SampleAirfields.Prototype()).Value, [], []);

        Assert.Equal(SimulationTime.Zero, replay.Start);
        Assert.Equal(SimulationTime.Zero, replay.End);
        Assert.Empty(replay.At(SimulationTime.Zero).Markers);
    }

    [Fact]
    public void The_replay_gives_a_clock_spanning_the_day()
    {
        var (_, replay) = OnTimeVisit();

        var clock = replay.NewClock();

        Assert.Equal(replay.Start, clock.Now);
        Assert.Equal(replay.End, clock.End);
    }

    [Fact]
    public void A_landing_aircraft_is_on_the_runway_and_the_fraction_is_how_far_through_its_roll()
    {
        var (_, replay) = OnTimeVisit();

        var marker = MarkerAt(replay, At(5, 58, 37.5));

        Assert.Equal(Placement.Landing, marker.Placement);
        Assert.Equal(new RoutePoint(Node(1), Node(1), 0.5), marker.Position);
        Assert.Equal(new RunwayId(1), marker.Runway);
    }

    [Fact]
    public void After_leaving_the_runway_the_aircraft_taxis_along_the_route_to_its_stand()
    {
        var (_, replay) = OnTimeVisit();

        Assert.Equal(new RoutePoint(Node(1), Node(2), 0), MarkerAt(replay, At(5, 59, 5)).Position);
        Assert.Equal(new RoutePoint(Node(1), Node(2), 0.5), MarkerAt(replay, At(5, 59, 20)).Position);
        Assert.Equal(new RoutePoint(Node(2), Node(4), 0), MarkerAt(replay, At(5, 59, 35)).Position);
        Assert.Equal(Placement.Taxiing, MarkerAt(replay, At(5, 59, 35)).Placement);
    }

    [Fact]
    public void At_the_gate_the_aircraft_sits_on_the_gate_stand_until_pushback()
    {
        var (_, replay) = OnTimeVisit();

        var arriving = MarkerAt(replay, At(6, 0));
        var leaving = MarkerAt(replay, At(6, 59, 59));

        Assert.Equal(Placement.AtGate, arriving.Placement);
        Assert.Equal(new RoutePoint(Node(4), Node(4), 0), arriving.Position);
        Assert.Equal(Placement.AtGate, leaving.Placement);
    }

    [Fact]
    public void After_pushback_the_aircraft_taxis_to_the_runway()
    {
        var (_, replay) = OnTimeVisit();

        var pushedBack = MarkerAt(replay, At(7, 0));
        var atJunction = MarkerAt(replay, At(7, 0, 25));

        Assert.Equal(Placement.Taxiing, pushedBack.Placement);
        Assert.Equal(new RoutePoint(Node(4), Node(2), 0), pushedBack.Position);
        Assert.Equal(new RoutePoint(Node(2), Node(1), 0), atJunction.Position);
    }

    [Fact]
    public void The_takeoff_roll_is_on_the_runway_and_then_the_aircraft_is_gone()
    {
        var (_, replay) = OnTimeVisit();

        var halfway = MarkerAt(replay, At(7, 1, 17.5));

        Assert.Equal(Placement.TakingOff, halfway.Placement);
        Assert.Equal(new RoutePoint(Node(1), Node(1), 0.5), halfway.Position);
        Assert.Equal(new RunwayId(1), halfway.Runway);
        Assert.Empty(replay.At(At(7, 1, 40)).Markers);
    }

    [Fact]
    public void A_marker_says_which_flight_airline_and_size_it_is()
    {
        var (_, replay) = OnTimeVisit();

        var marker = MarkerAt(replay, At(6, 30));

        Assert.Equal(new FlightId(1), marker.Flight);
        Assert.Equal(new AirlineId(1), marker.Airline);
        Assert.Equal(AircraftSizeClass.Medium, marker.Size);
    }

    [Fact]
    public void An_aircraft_waits_in_the_air_while_the_runway_is_busy()
    {
        var (day, replay) = Play(
            LateBy(),
            Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate2, At(6, 0), At(7, 0)));
        var waiting = day.Outcomes.OrderByDescending(outcome => outcome.Landing).First();
        Assert.True(waiting.Landing > waiting.ArrivalRequested);

        var snapshot = replay.At(Midpoint(waiting.ArrivalRequested, waiting.Landing!.Value));

        var marker = MarkerOf(snapshot, waiting.Flight.Value);
        Assert.Equal(Placement.Airborne, marker.Placement);
        Assert.Equal(0, marker.QueuePosition);
        Assert.Equal(1, snapshot.Queues.Airborne);
    }

    [Fact]
    public void Aircraft_waiting_in_the_air_are_queued_in_the_order_they_will_land()
    {
        var airfield = TestAirfields.ManyGates(4);
        var flights = Enumerable
            .Range(1, 4)
            .Select(number => Visit(number, AircraftSizeClass.Medium, new GateId(number), At(6, 0), At(7, 0)))
            .ToArray();
        var schedule = Schedule.Create(flights, airfield).Value;
        var day = new DaySimulation(schedule, DayRules.Calm, LateBy());
        day.RunToEnd();
        var replay = DayReplay.From(schedule, day.Outcomes, day.RunwayMovements);

        var snapshot = replay.At(day.Outcomes.Min(outcome => outcome.ArrivalRequested).Plus(Seconds(10)));

        var airborne = snapshot.Markers.Where(marker => marker.Placement == Placement.Airborne).ToList();
        var inLandingOrder = airborne.OrderBy(marker => OutcomeOf(day, marker.Flight.Value).Landing).ToList();
        Assert.Equal(3, airborne.Count);
        Assert.Equal([0, 1, 2], inLandingOrder.Select(marker => marker.QueuePosition));
    }

    [Fact]
    public void An_aircraft_with_no_free_gate_waits_at_its_stand_and_counts_as_waiting_for_a_gate()
    {
        var (day, replay) = Play(
            LateBy((1, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Super, _gate4, At(7, 5), At(10, 0)));
        var held = OutcomeOf(day, 2);

        var snapshot = replay.At(Midpoint(held.StandReached!.Value, held.GateAssigned!.Value));

        var marker = MarkerOf(snapshot, 2);
        Assert.Equal(Placement.WaitingAtStand, marker.Placement);
        Assert.Equal(new RoutePoint(Node(7), Node(7), 0), marker.Position);
        Assert.Equal(0, marker.QueuePosition);
        Assert.Equal(1, snapshot.Queues.WaitingForGate);
        Assert.Equal(1, snapshot.Queues.AtGates);
    }

    [Fact]
    public void An_aircraft_given_another_gate_taxis_from_its_planned_stand_to_the_new_one()
    {
        var (day, replay) = Play(
            LateBy((1, 30), (2, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate3, At(6, 0), At(7, 0)),
            Visit(3, AircraftSizeClass.Heavy, _gate3, At(7, 10), At(11, 0)));
        var assigned = OutcomeOf(day, 3).GateAssigned!.Value;

        var early = MarkerOf(replay.At(assigned.Plus(Seconds(10))), 3);
        var late = MarkerOf(replay.At(assigned.Plus(Seconds(25))), 3);

        Assert.Equal(Placement.Taxiing, early.Placement);
        Assert.Equal(new RoutePoint(Node(6), Node(3), 0.4), early.Position);
        Assert.Equal(new RoutePoint(Node(3), Node(7), 0), late.Position);
    }

    [Fact]
    public void An_aircraft_waiting_to_take_off_is_queued_at_the_runway_threshold()
    {
        var (day, replay) = Play(
            LateBy(),
            Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Medium, _gate2, At(6, 0), At(7, 0)));
        var waiting = day.Outcomes.OrderByDescending(outcome => outcome.Takeoff).First();
        Assert.True(waiting.Takeoff > waiting.DepartureRequested);

        var snapshot = replay.At(Midpoint(waiting.DepartureRequested!.Value, waiting.Takeoff!.Value));

        var marker = MarkerOf(snapshot, waiting.Flight.Value);
        Assert.Equal(Placement.QueuedForTakeoff, marker.Placement);
        Assert.Equal(new RoutePoint(Node(1), Node(1), 0), marker.Position);
        Assert.Equal(0, marker.QueuePosition);
        Assert.Equal(1, snapshot.Queues.QueuedForTakeoff);
    }

    [Fact]
    public void A_diverted_aircraft_circles_until_it_gives_up_and_then_disappears()
    {
        var airfield = TestAirfields.ManyGates(25);
        var flights = Enumerable
            .Range(1, 25)
            .Select(number => Visit(number, AircraftSizeClass.Medium, new GateId(number), At(6, 0), At(7, 0)))
            .ToArray();
        var schedule = Schedule.Create(flights, airfield).Value;
        var day = new DaySimulation(schedule, DayRules.Calm, seed: 1);
        day.RunToEnd();
        var replay = DayReplay.From(schedule, day.Outcomes, day.RunwayMovements);
        var diverted = day.Outcomes.First(outcome => outcome.Status == FlightStatus.Diverted);
        var justBefore = diverted.DivertedAt!.Value.Minus(Seconds(1));

        var circling = MarkerOf(replay.At(justBefore), diverted.Flight.Value);

        Assert.Equal(Placement.Airborne, circling.Placement);
        Assert.Equal(justBefore.Minus(diverted.ScheduledArrival), circling.Behind);
        Assert.DoesNotContain(replay.At(diverted.DivertedAt.Value).Markers, marker => marker.Flight == diverted.Flight);
    }

    [Fact]
    public void Behind_schedule_counts_from_the_scheduled_arrival_until_the_aircraft_is_in_block()
    {
        var (day, replay) = Play(LateBy((1, 40)), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));
        var inBlock = OutcomeOf(day, 1).InBlock!.Value;

        var marker = MarkerAt(replay, inBlock.Minus(Seconds(10)));

        Assert.Equal(At(6, 39, 50).Minus(At(6, 0)), marker.Behind);
    }

    [Fact]
    public void Behind_schedule_counts_from_the_scheduled_departure_once_the_aircraft_is_in_block()
    {
        var (_, replay) = Play(LateBy((1, 40)), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));

        var earlyAtGate = MarkerAt(replay, At(6, 50));
        var lateAtGate = MarkerAt(replay, At(7, 10));

        Assert.Equal(SimulationTime.Zero, earlyAtGate.Behind);
        Assert.Equal(Minutes(10), lateAtGate.Behind);
    }

    [Fact]
    public void After_pushback_the_lateness_is_the_departure_delay_the_score_counts()
    {
        var (day, replay) = Play(LateBy((1, 40)), Visit(1, AircraftSizeClass.Medium, _gate1, At(6, 0), At(7, 0)));
        var offBlock = OutcomeOf(day, 1).OffBlock!.Value;

        var taxiingOut = MarkerAt(replay, offBlock.Plus(Seconds(30)));
        var onRunway = MarkerAt(replay, At(7, 25, 57));

        Assert.Equal(Placement.Taxiing, taxiingOut.Placement);
        Assert.Equal(Minutes(25), taxiingOut.Behind);
        Assert.Equal(Placement.TakingOff, onRunway.Placement);
        Assert.Equal(Minutes(25), onRunway.Behind);
    }

    [Fact]
    public void An_on_time_flight_is_never_behind_schedule()
    {
        var (_, replay) = OnTimeVisit();

        var behind = Enumerable
            .Range(0, 60)
            .Select(step => replay.At(replay.Start.Plus(Seconds(step * 100))))
            .SelectMany(snapshot => snapshot.Markers)
            .Select(marker => marker.Behind);

        Assert.All(behind, lateness => Assert.Equal(SimulationTime.Zero, lateness));
    }

    [Fact]
    public void A_flight_that_has_not_finished_its_day_cannot_be_replayed()
    {
        var schedule = SampleSchedules.Prototype();
        var day = new DaySimulation(schedule, DayRules.Calm, seed: 1);
        day.RunUntil(At(6, 30));

        var failure = Assert.Throws<ArgumentException>(
            () => DayReplay.From(schedule, day.Outcomes, day.RunwayMovements));

        Assert.Contains("has not finished", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Playing_a_day_gives_its_replay()
    {
        var schedule = SampleSchedules.Prototype();

        var result = Day.Play(schedule, DayRules.Calm, ScoringRules.Default, seed: 1);

        Assert.Equal(result.Outcomes.Min(outcome => outcome.ArrivalRequested), result.Replay.Start);
        Assert.True(result.Replay.End >= result.Outcomes.Max(outcome => outcome.Takeoff));
        Assert.Empty(result.Replay.At(result.Replay.End).Markers);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    [InlineData(5UL)]
    [InlineData(6UL)]
    public void On_a_busy_day_every_marker_is_in_the_phase_its_milestones_say(ulong seed)
    {
        var day = PlayBusyDay(seed);
        var replay = DayReplay.From(day.Schedule, day.Simulation.Outcomes, day.Simulation.RunwayMovements);
        var outcomes = day.Simulation.Outcomes.ToDictionary(outcome => outcome.Flight);

        foreach (var time in SampleTimes(replay, day.Simulation))
        {
            var snapshot = replay.At(time);
            AssertConsistent(snapshot, outcomes, day.Simulation.RunwayMovements);
        }
    }

    [Fact]
    public void The_busy_days_really_show_every_kind_of_phase()
    {
        var placements = new HashSet<Placement>();

        foreach (var seed in new[] { 1UL, 2UL, 3UL, 4UL, 5UL, 6UL })
        {
            var day = PlayBusyDay(seed);
            var replay = DayReplay.From(day.Schedule, day.Simulation.Outcomes, day.Simulation.RunwayMovements);

            foreach (var time in SampleTimes(replay, day.Simulation))
            {
                placements.UnionWith(replay.At(time).Markers.Select(marker => marker.Placement));
            }
        }

        Assert.Equal(Enum.GetValues<Placement>().Order(), placements.Order());
    }

    private static (Schedule Schedule, DaySimulation Simulation) PlayBusyDay(ulong seed)
    {
        var schedule = TestSchedules.Busy(seed, 70, airlines: 3);
        var simulation = new DaySimulation(schedule, DayRules.Default, seed);
        simulation.RunToEnd();
        return (schedule, simulation);
    }

    private static IEnumerable<SimulationTime> SampleTimes(DayReplay replay, DaySimulation simulation)
    {
        var edgeTimes = simulation.Outcomes
            .SelectMany(MilestonesOf)
            .SelectMany(milestone => new[] { milestone.Minus(Seconds(0.001)), milestone, milestone.Plus(Seconds(0.001)) });
        var regularTimes = Enumerable
            .Range(0, (int)((replay.End.TotalSeconds - replay.Start.TotalSeconds) / 97) + 2)
            .Select(step => replay.Start.Plus(Seconds(step * 97)));

        return regularTimes.Concat(edgeTimes).Append(replay.Start.Minus(Seconds(5))).Append(replay.End.Plus(Seconds(5)));
    }

    private static IEnumerable<SimulationTime> MilestonesOf(FlightOutcome outcome) =>
        new[]
        {
            outcome.ArrivalRequested,
            outcome.Landing,
            outcome.StandReached,
            outcome.GateAssigned,
            outcome.InBlock,
            outcome.OffBlock,
            outcome.DepartureRequested,
            outcome.Takeoff,
            outcome.DivertedAt,
        }.OfType<SimulationTime>();

    private static void AssertConsistent(
        ReplaySnapshot snapshot,
        IReadOnlyDictionary<FlightId, FlightOutcome> outcomes,
        IReadOnlyList<RunwayMovement> movements)
    {
        var time = snapshot.Time;
        var visible = snapshot.Markers.Select(marker => marker.Flight).ToHashSet();

        Assert.Equal(snapshot.Markers.Count, visible.Count);

        foreach (var outcome in outcomes.Values)
        {
            Assert.Equal(IsOnTheAirfield(outcome, movements, time), visible.Contains(outcome.Flight));
        }

        foreach (var marker in snapshot.Markers)
        {
            Assert.True(IsInPhase(marker, outcomes[marker.Flight], movements, time), $"{marker.Placement} at {time.TotalSeconds}s");
            Assert.InRange(marker.Position.Fraction, 0, 1);
            Assert.True(marker.Behind >= SimulationTime.Zero);
        }

        Assert.All(
            snapshot.Markers.Where(marker => marker.Placement == Placement.AtGate).GroupBy(marker => marker.Position.From),
            gate => Assert.Single(gate));
        Assert.Equal(CountOf(snapshot, Placement.Airborne), snapshot.Queues.Airborne);
        Assert.Equal(CountOf(snapshot, Placement.WaitingAtStand), snapshot.Queues.WaitingForGate);
        Assert.Equal(CountOf(snapshot, Placement.QueuedForTakeoff), snapshot.Queues.QueuedForTakeoff);
        Assert.Equal(CountOf(snapshot, Placement.AtGate), snapshot.Queues.AtGates);
    }

    private static int CountOf(ReplaySnapshot snapshot, Placement placement) =>
        snapshot.Markers.Count(marker => marker.Placement == placement);

    private static RunwayMovement MovementOf(FlightOutcome outcome, IReadOnlyList<RunwayMovement> movements, MovementKind kind) =>
        movements.Single(movement => movement.Request.Flight == outcome.Flight && movement.Request.Kind == kind);

    private static bool IsOnTheAirfield(FlightOutcome outcome, IReadOnlyList<RunwayMovement> movements, SimulationTime time)
    {
        var exit = outcome.Status == FlightStatus.Diverted
            ? outcome.DivertedAt!.Value
            : MovementOf(outcome, movements, MovementKind.Departure).Vacated;

        return time >= outcome.ArrivalRequested && time < exit;
    }

    private static bool InWindow(SimulationTime time, SimulationTime? from, SimulationTime? until) =>
        from is { } start && until is { } end && time >= start && time < end;

    private static bool IsInPhase(
        FlightMarker marker,
        FlightOutcome outcome,
        IReadOnlyList<RunwayMovement> movements,
        SimulationTime time) =>
        marker.Placement switch
        {
            Placement.Airborne => time < (outcome.Landing ?? outcome.DivertedAt!.Value),
            Placement.Landing => IsRolling(marker, outcome, movements, time, MovementKind.Arrival),
            Placement.TakingOff => IsRolling(marker, outcome, movements, time, MovementKind.Departure),
            Placement.Taxiing => IsTaxiing(outcome, movements, time),
            Placement.WaitingAtStand => InWindow(time, outcome.StandReached, outcome.GateAssigned),
            Placement.AtGate => InWindow(time, outcome.InBlock, outcome.OffBlock),
            Placement.QueuedForTakeoff => InWindow(time, outcome.DepartureRequested, outcome.Takeoff),
            _ => false,
        };

    private static bool IsRolling(
        FlightMarker marker,
        FlightOutcome outcome,
        IReadOnlyList<RunwayMovement> movements,
        SimulationTime time,
        MovementKind kind) =>
        movements.Any(movement =>
            movement.Request.Flight == outcome.Flight
            && movement.Request.Kind == kind
            && movement.Runway == marker.Runway
            && time >= movement.Start
            && time < movement.Vacated);

    private static bool IsTaxiing(FlightOutcome outcome, IReadOnlyList<RunwayMovement> movements, SimulationTime time) =>
        InWindow(time, MovementOf(outcome, movements, MovementKind.Arrival).Vacated, outcome.StandReached)
        || InWindow(time, outcome.GateAssigned, outcome.InBlock)
        || InWindow(time, outcome.OffBlock, outcome.DepartureRequested);
}
