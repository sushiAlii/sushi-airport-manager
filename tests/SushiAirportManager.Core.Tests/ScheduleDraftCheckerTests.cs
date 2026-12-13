using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ScheduleDraftCheckerTests
{
    private static readonly Airfield _airfield = SampleAirfields.Prototype();

    private static FlightDraft Draft(int id, AircraftSizeClass size, int gate, string arrival, string departure) =>
        new(new FlightId(id), new AirlineId(1), size, new GateId(gate), arrival, departure);

    private static DraftReport Check(params FlightDraft[] drafts) => ScheduleDraftChecker.Check(drafts, _airfield);

    [Fact]
    public void Valid_drafts_become_a_schedule_with_no_messages()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "06:00", "07:00"),
            Draft(2, AircraftSizeClass.Heavy, 3, "06:00", "08:00"));

        Assert.True(report.CanRun);
        Assert.Equal(2, report.Schedule!.Flights.Count);
        Assert.False(report.HasMessages);
        Assert.Empty(report.MessagesFor(new FlightId(1)));
    }

    [Fact]
    public void The_morning_rush_survives_a_round_trip_through_drafts()
    {
        var rush = SampleSchedules.MorningRush();
        var drafts = rush.Flights.Select(flight => new FlightDraft(
            flight.Id,
            flight.Airline,
            flight.Size,
            flight.Gate,
            ClockTimes.Format(flight.Arrival),
            ClockTimes.Format(flight.Departure)));

        var report = ScheduleDraftChecker.Check([.. drafts], _airfield);

        Assert.True(report.CanRun);
        Assert.Equal(rush.Flights, report.Schedule!.Flights);
    }

    [Fact]
    public void An_arrival_that_is_not_a_time_is_reported_for_that_flight()
    {
        var report = Check(Draft(1, AircraftSizeClass.Medium, 1, "6.00", "07:00"));

        Assert.False(report.CanRun);
        Assert.Null(report.Schedule);
        Assert.Equal(["Flight 1 arrival must be a time like 06:30."], report.MessagesFor(new FlightId(1)));
    }

    [Fact]
    public void A_departure_with_impossible_minutes_is_reported_for_that_flight()
    {
        var report = Check(Draft(1, AircraftSizeClass.Medium, 1, "06:00", "07:75"));

        Assert.Equal(["Flight 1 departure minutes must be 00 to 59."], report.MessagesFor(new FlightId(1)));
    }

    [Fact]
    public void Both_times_of_a_flight_can_be_reported_together()
    {
        var report = Check(Draft(1, AircraftSizeClass.Medium, 1, "abc", "07:75"));

        Assert.Equal(
            ["Flight 1 arrival must be a time like 06:30.", "Flight 1 departure minutes must be 00 to 59."],
            report.MessagesFor(new FlightId(1)));
    }

    [Fact]
    public void Only_flights_with_a_bad_time_get_a_time_message()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "oops", "07:00"),
            Draft(2, AircraftSizeClass.Medium, 2, "06:00", "07:00"));

        Assert.NotEmpty(report.MessagesFor(new FlightId(1)));
        Assert.Empty(report.MessagesFor(new FlightId(2)));
    }

    [Fact]
    public void An_aircraft_too_large_for_its_gate_is_reported_for_that_flight()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Heavy, 1, "06:00", "08:00"),
            Draft(2, AircraftSizeClass.Medium, 2, "06:00", "08:00"));

        Assert.False(report.CanRun);
        Assert.Equal(["Flight 1 is Heavy but gate A1 takes at most Medium."], report.MessagesFor(new FlightId(1)));
        Assert.Empty(report.MessagesFor(new FlightId(2)));
    }

    [Fact]
    public void A_gate_overlap_is_reported_for_both_flights()
    {
        var report = Check(
            Draft(1, AircraftSizeClass.Medium, 1, "06:00", "07:00"),
            Draft(2, AircraftSizeClass.Medium, 1, "06:30", "07:30"));

        var expected = "Flights 1 and 2 overlap at gate A1.";
        Assert.Equal([expected], report.MessagesFor(new FlightId(1)));
        Assert.Equal([expected], report.MessagesFor(new FlightId(2)));
    }

    [Fact]
    public void A_departure_that_comes_too_soon_is_reported()
    {
        var report = Check(Draft(1, AircraftSizeClass.Medium, 1, "06:00", "06:10"));

        Assert.Single(report.MessagesFor(new FlightId(1)));
        Assert.Contains("minutes between arrival and departure", report.MessagesFor(new FlightId(1))[0], StringComparison.Ordinal);
    }

    [Fact]
    public void A_flight_with_several_issues_lists_each_of_them()
    {
        var report = Check(Draft(1, AircraftSizeClass.Heavy, 1, "06:00", "06:10"));

        Assert.Equal(2, report.MessagesFor(new FlightId(1)).Count);
    }

    [Fact]
    public void An_empty_draft_is_a_valid_schedule_that_cannot_be_run()
    {
        var report = ScheduleDraftChecker.Check([], _airfield);

        Assert.NotNull(report.Schedule);
        Assert.False(report.CanRun);
        Assert.False(report.HasMessages);
    }

    [Fact]
    public void A_flight_nobody_mentioned_has_no_messages()
    {
        var report = Check(Draft(1, AircraftSizeClass.Heavy, 1, "06:00", "08:00"));

        Assert.Empty(report.MessagesFor(new FlightId(404)));
    }
}
