using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ScheduleIssueTextTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static readonly FlightId _seven = new(7);
    private static readonly FlightId _nine = new(9);

    private static string Describe(ScheduleIssue issue) => ScheduleIssueText.Describe(issue, _airfield);

    [Fact]
    public void A_duplicate_flight_is_named()
    {
        Assert.Equal("Flight 7 appears more than once.", Describe(new DuplicateFlight(_seven)));
    }

    [Fact]
    public void An_undefined_size_is_described()
    {
        Assert.Equal("Flight 7 has no valid aircraft size.", Describe(new UndefinedSizeClass(_seven)));
    }

    [Fact]
    public void An_unknown_gate_is_described()
    {
        Assert.Equal("Flight 7 uses a gate that does not exist.", Describe(new UnknownGate(_seven, new GateId(99))));
    }

    [Fact]
    public void A_size_that_does_not_fit_names_the_gate_and_both_sizes()
    {
        var issue = new SizeExceedsGate(_seven, new GateId(1), AircraftSizeClass.Heavy, AircraftSizeClass.Medium);

        Assert.Equal("Flight 7 is Heavy but gate A1 takes at most Medium.", Describe(issue));
    }

    [Fact]
    public void A_departure_too_soon_gives_the_required_turnaround_in_minutes()
    {
        var issue = new DepartureTooSoon(_seven, SimulationTime.FromSeconds(45 * 60));

        Assert.Equal("Flight 7 needs at least 45 minutes between arrival and departure.", Describe(issue));
    }

    [Fact]
    public void A_gate_overlap_names_both_flights_and_the_gate()
    {
        var issue = new GateOverlap(new GateId(2), _seven, _nine);

        Assert.Equal("Flights 7 and 9 overlap at gate A2.", Describe(issue));
    }

    [Fact]
    public void A_gate_missing_from_the_airfield_is_shown_by_its_number()
    {
        var issue = new GateOverlap(new GateId(42), _seven, _nine);

        Assert.Equal("Flights 7 and 9 overlap at gate #42.", Describe(issue));
    }

    [Fact]
    public void Every_issue_names_the_flights_it_concerns()
    {
        Assert.Equal([_seven], ScheduleIssueText.FlightsOf(new DuplicateFlight(_seven)));
        Assert.Equal([_seven], ScheduleIssueText.FlightsOf(new UndefinedSizeClass(_seven)));
        Assert.Equal([_seven], ScheduleIssueText.FlightsOf(new UnknownGate(_seven, new GateId(1))));
        Assert.Equal(
            [_seven],
            ScheduleIssueText.FlightsOf(new SizeExceedsGate(_seven, new GateId(1), AircraftSizeClass.Heavy, AircraftSizeClass.Medium)));
        Assert.Equal([_seven], ScheduleIssueText.FlightsOf(new DepartureTooSoon(_seven, SimulationTime.Zero)));
        Assert.Equal([_seven, _nine], ScheduleIssueText.FlightsOf(new GateOverlap(new GateId(1), _seven, _nine)));
    }

    [Fact]
    public void Every_issue_the_validator_can_report_has_a_description()
    {
        var flights = new[]
        {
            new Flight(_seven, new AirlineId(1), AircraftSizeClass.Super, new GateId(1), At(6, 0), At(6, 10)),
            new Flight(_seven, new AirlineId(1), (AircraftSizeClass)99, new GateId(99), At(6, 0), At(6, 10)),
            new Flight(_nine, new AirlineId(1), AircraftSizeClass.Medium, new GateId(2), At(6, 0), At(8, 0)),
            new Flight(new FlightId(11), new AirlineId(1), AircraftSizeClass.Medium, new GateId(2), At(6, 30), At(8, 30)),
        };

        var issues = Schedule.Create(flights, _airfield).Error;

        Assert.NotEmpty(issues);
        Assert.All(issues, issue => Assert.False(string.IsNullOrWhiteSpace(Describe(issue))));
        Assert.All(issues, issue => Assert.NotEmpty(ScheduleIssueText.FlightsOf(issue)));
    }

    private static SimulationTime At(int hour, int minute) =>
        SimulationTime.FromSeconds((hour * 3_600) + (minute * 60));
}
