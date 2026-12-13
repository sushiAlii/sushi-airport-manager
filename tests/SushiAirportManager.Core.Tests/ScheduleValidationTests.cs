using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ScheduleValidationTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static SimulationTime Minutes(double minutes) => SimulationTime.FromSeconds(minutes * 60);

    private static Flight FlightOf(
        int id,
        int gate,
        AircraftSizeClass size,
        double arrivalMinutes,
        double departureMinutes) =>
        new(
            new FlightId(id),
            new AirlineId(1),
            size,
            new GateId(gate),
            Minutes(arrivalMinutes),
            Minutes(departureMinutes));

    private static Schedule ScheduleOf(params Flight[] flights) => Schedule.Create(flights, _airfield).Value;

    private static IReadOnlyList<ScheduleIssue> IssuesOf(params Flight[] flights)
    {
        var result = Schedule.Create(flights, _airfield);

        Assert.False(result.IsSuccess);
        return result.Error;
    }

    [Fact]
    public void A_valid_schedule_is_created()
    {
        var result = Schedule.Create(
            [
                FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60),
                FlightOf(2, 2, AircraftSizeClass.Medium, 10, 70),
            ],
            _airfield);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Flights.Count);
    }

    [Fact]
    public void Flights_are_listed_in_arrival_order()
    {
        var schedule = ScheduleOf(
            FlightOf(2, 2, AircraftSizeClass.Medium, 30, 90),
            FlightOf(1, 1, AircraftSizeClass.Medium, 10, 70));

        Assert.Equal([new FlightId(1), new FlightId(2)], schedule.Flights.Select(flight => flight.Id));
    }

    [Fact]
    public void Duplicate_flight_ids_are_reported() =>
        Assert.Contains(
            new DuplicateFlight(new FlightId(1)),
            IssuesOf(
                FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60),
                FlightOf(1, 2, AircraftSizeClass.Medium, 0, 60)));

    [Fact]
    public void A_flight_at_an_unknown_gate_is_reported() =>
        Assert.Contains(
            new UnknownGate(new FlightId(1), new GateId(99)),
            IssuesOf(FlightOf(1, 99, AircraftSizeClass.Medium, 0, 60)));

    [Fact]
    public void An_aircraft_too_large_for_its_gate_is_reported() =>
        Assert.Contains(
            new SizeExceedsGate(new FlightId(1), new GateId(1), AircraftSizeClass.Heavy, AircraftSizeClass.Medium),
            IssuesOf(FlightOf(1, 1, AircraftSizeClass.Heavy, 0, 120)));

    [Fact]
    public void An_undefined_size_class_is_reported_instead_of_throwing()
    {
        var undefinedSize = (AircraftSizeClass)99;

        var issues = IssuesOf(FlightOf(1, 1, undefinedSize, 0, 60));

        Assert.Equal([new UndefinedSizeClass(new FlightId(1))], issues);
    }

    [Fact]
    public void Editing_in_a_flight_with_an_undefined_size_class_fails_without_throwing()
    {
        var original = ScheduleOf(FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60));

        var edited = original.WithFlight(FlightOf(2, 2, (AircraftSizeClass)99, 0, 60));

        Assert.False(edited.IsSuccess);
    }

    [Fact]
    public void A_departure_before_the_minimum_turnaround_is_reported() =>
        Assert.Contains(
            new DepartureTooSoon(new FlightId(1), Turnaround.MinimumFor(AircraftSizeClass.Medium)),
            IssuesOf(FlightOf(1, 1, AircraftSizeClass.Medium, 0, 30)));

    [Fact]
    public void Departing_exactly_at_the_minimum_turnaround_is_allowed()
    {
        var result = Schedule.Create([FlightOf(1, 1, AircraftSizeClass.Medium, 0, 45)], _airfield);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Two_flights_overlapping_at_a_gate_are_reported() =>
        Assert.Contains(
            new GateOverlap(new GateId(1), new FlightId(1), new FlightId(2)),
            IssuesOf(
                FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60),
                FlightOf(2, 1, AircraftSizeClass.Medium, 30, 90)));

    [Fact]
    public void A_flight_wholly_inside_another_at_the_same_gate_is_reported() =>
        Assert.Contains(
            new GateOverlap(new GateId(3), new FlightId(1), new FlightId(3)),
            IssuesOf(
                FlightOf(1, 3, AircraftSizeClass.Medium, 0, 200),
                FlightOf(2, 3, AircraftSizeClass.Medium, 10, 60),
                FlightOf(3, 3, AircraftSizeClass.Medium, 100, 160)));

    [Fact]
    public void The_next_flight_may_arrive_once_the_gate_release_buffer_has_passed()
    {
        var gateFree = 60 + Schedule.GateReleaseBuffer.TotalSeconds / 60;

        var result = Schedule.Create(
            [
                FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60),
                FlightOf(2, 1, AircraftSizeClass.Medium, gateFree, gateFree + 60),
            ],
            _airfield);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Arriving_inside_the_gate_release_buffer_is_reported()
    {
        var tooEarly = 60 + Schedule.GateReleaseBuffer.TotalSeconds / 60 - 1;

        Assert.Contains(
            new GateOverlap(new GateId(1), new FlightId(1), new FlightId(2)),
            IssuesOf(
                FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60),
                FlightOf(2, 1, AircraftSizeClass.Medium, tooEarly, tooEarly + 60)));
    }

    [Fact]
    public void Every_issue_is_reported_together()
    {
        var issues = IssuesOf(
            FlightOf(1, 99, AircraftSizeClass.Medium, 0, 60),
            FlightOf(1, 1, AircraftSizeClass.Heavy, 0, 30));

        Assert.Contains(new DuplicateFlight(new FlightId(1)), issues);
        Assert.Contains(new UnknownGate(new FlightId(1), new GateId(99)), issues);
        Assert.Contains(
            new SizeExceedsGate(new FlightId(1), new GateId(1), AircraftSizeClass.Heavy, AircraftSizeClass.Medium),
            issues);
    }

    [Fact]
    public void Adding_a_flight_returns_a_new_schedule()
    {
        var original = ScheduleOf(FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60));

        var edited = original.WithFlight(FlightOf(2, 2, AircraftSizeClass.Medium, 10, 70));

        Assert.True(edited.IsSuccess);
        Assert.Equal(2, edited.Value.Flights.Count);
        Assert.Single(original.Flights);
    }

    [Fact]
    public void Adding_a_flight_with_an_existing_id_replaces_it()
    {
        var original = ScheduleOf(FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60));

        var edited = original.WithFlight(FlightOf(1, 2, AircraftSizeClass.Medium, 20, 80));

        Assert.True(edited.IsSuccess);
        var only = Assert.Single(edited.Value.Flights);
        Assert.Equal(new GateId(2), only.Gate);
    }

    [Fact]
    public void An_invalid_edit_fails_and_leaves_the_original_untouched()
    {
        var original = ScheduleOf(FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60));

        var edited = original.WithFlight(FlightOf(2, 1, AircraftSizeClass.Medium, 30, 90));

        Assert.False(edited.IsSuccess);
        Assert.Contains(new GateOverlap(new GateId(1), new FlightId(1), new FlightId(2)), edited.Error);
        Assert.Single(original.Flights);
    }

    [Fact]
    public void Removing_a_flight_returns_a_schedule_without_it()
    {
        var original = ScheduleOf(
            FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60),
            FlightOf(2, 2, AircraftSizeClass.Medium, 10, 70));

        var edited = original.WithoutFlight(new FlightId(1));

        Assert.Equal([new FlightId(2)], edited.Flights.Select(flight => flight.Id));
        Assert.Equal(2, original.Flights.Count);
    }

    [Fact]
    public void Removing_an_unknown_flight_changes_nothing()
    {
        var original = ScheduleOf(FlightOf(1, 1, AircraftSizeClass.Medium, 0, 60));

        var edited = original.WithoutFlight(new FlightId(42));

        Assert.Equal(original.Flights, edited.Flights);
    }
}
