using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class DaySimulationGrowthTests
{
    private static readonly GateId _gate4 = new(4);
    private static readonly GateId _newGate = new(5);
    private static readonly SiteId _firstGate = new(1);
    private static readonly SiteId _northTaxiway = new(3);

    private static SimulationTime Seconds(double seconds) => SimulationTime.FromSeconds(seconds);

    private static SimulationTime Minutes(double minutes) => Seconds(minutes * 60);

    private static SimulationTime At(int hour, int minute) => Minutes((hour * 60) + minute);

    private static Flight Visit(int id, AircraftSizeClass size, GateId gate, SimulationTime arrival, SimulationTime departure) =>
        new(new FlightId(id), new AirlineId(1), size, gate, arrival, departure);

    private static Func<Flight, FlightLuck> LateBy(params (int Flight, double Minutes)[] lateness) =>
        flight => new FlightLuck(
            Minutes(lateness.Where(entry => entry.Flight == flight.Id.Value).Select(entry => entry.Minutes).FirstOrDefault()),
            Turnaround.MinimumFor(flight.Size));

    private static DaySimulation Day(Func<Flight, FlightLuck> luckOf, params Flight[] flights) =>
        new(Schedule.Create(flights, SampleAirfields.Prototype()).Value, DayRules.Calm, luckOf);

    private static Airfield WithGate(AircraftSizeClass size) => SampleAirfields.Prototype().With(_firstGate, size).Value;

    private static FlightOutcome OutcomeOf(DaySimulation day, int flight) =>
        day.Outcomes.Single(outcome => outcome.Flight == new FlightId(flight));

    private static DaySimulation SuperFlightHoldingForItsGate()
    {
        var day = Day(
            LateBy((1, 40)),
            Visit(1, AircraftSizeClass.Medium, _gate4, At(6, 0), At(7, 0)),
            Visit(2, AircraftSizeClass.Super, _gate4, At(7, 5), At(10, 0)));

        day.RunUntil(At(7, 10));

        return day;
    }

    [Fact]
    public void A_new_gate_that_fits_is_given_to_the_aircraft_holding_for_a_gate_at_once()
    {
        var day = SuperFlightHoldingForItsGate();
        var reached = OutcomeOf(day, 2).StandReached!.Value;

        Assert.Equal(FlightStatus.HoldingForGate, OutcomeOf(day, 2).Status);

        day.GrowTo(WithGate(AircraftSizeClass.Super));

        var taxiing = OutcomeOf(day, 2);
        Assert.Equal(FlightStatus.Inbound, taxiing.Status);
        Assert.Equal(_newGate, taxiing.ActualGate);

        day.RunToEnd();

        var held = OutcomeOf(day, 2);
        Assert.Equal(At(7, 10).Plus(Seconds(70)), held.InBlock);
        Assert.Equal([new DelaySegment(DelayCause.GateWait, At(7, 10).Minus(reached))], held.Delays);
        Assert.Equal(FlightStatus.Departed, held.Status);
    }

    [Fact]
    public void A_new_gate_that_is_too_small_leaves_the_holder_waiting()
    {
        var day = SuperFlightHoldingForItsGate();

        day.GrowTo(WithGate(AircraftSizeClass.Light));

        var held = OutcomeOf(day, 2);
        Assert.Equal(FlightStatus.HoldingForGate, held.Status);
        Assert.Null(held.ActualGate);

        day.RunToEnd();

        Assert.Equal(_gate4, OutcomeOf(day, 2).ActualGate);
    }

    [Fact]
    public void A_flight_planned_for_a_new_gate_is_refused_until_the_gate_exists_and_then_flies()
    {
        var day = Day(LateBy(), Visit(1, AircraftSizeClass.Medium, new GateId(1), At(6, 0), At(7, 0)));
        var onTheNewGate = Visit(2, AircraftSizeClass.Medium, _newGate, At(8, 0), At(9, 0));

        Assert.Throws<ArgumentException>(() => day.Add(onTheNewGate));

        day.GrowTo(WithGate(AircraftSizeClass.Medium));
        day.Add(onTheNewGate);
        day.RunToEnd();

        var flown = OutcomeOf(day, 2);
        Assert.Equal(_newGate, flown.ActualGate);
        Assert.Equal(FlightStatus.Departed, flown.Status);
    }

    [Fact]
    public void Growing_with_a_taxiway_changes_nothing_that_is_already_in_flight()
    {
        var schedule = SampleSchedules.MorningRush();
        var untouched = new DaySimulation(schedule, DayRules.Default, 7UL);
        var grown = new DaySimulation(schedule, DayRules.Default, 7UL);

        grown.RunUntil(At(7, 0));
        grown.GrowTo(schedule.Airfield.With(_northTaxiway, null).Value);
        grown.RunToEnd();
        untouched.RunToEnd();

        Assert.Equal(untouched.Milestones, grown.Milestones);
        Assert.Equal(untouched.RunwayMovements, grown.RunwayMovements);
    }

    [Fact]
    public void Growing_to_the_airfield_it_already_has_changes_nothing()
    {
        var schedule = SampleSchedules.MorningRush();
        var day = new DaySimulation(schedule, DayRules.Calm, 3UL);

        day.GrowTo(schedule.Airfield);
        day.RunToEnd();

        Assert.All(day.Outcomes, outcome => Assert.Equal(FlightStatus.Departed, outcome.Status));
    }

    [Fact]
    public void Growing_cannot_remove_or_change_what_exists()
    {
        var day = Day(LateBy(), Visit(1, AircraftSizeClass.Medium, new GateId(1), At(6, 0), At(7, 0)));

        Assert.Throws<ArgumentException>(() => day.GrowTo(TestAirfields.ManyGates(2)));
        Assert.Throws<ArgumentException>(() => day.GrowTo(TestAirfields.TwoRunways()));
    }

    [Fact]
    public void Growing_needs_an_airfield() =>
        Assert.Throws<ArgumentNullException>(() => Day(LateBy()).GrowTo(null!));
}
