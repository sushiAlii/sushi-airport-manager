using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Core.Tests;

public sealed class SampleScheduleTests
{
    [Fact]
    public void The_prototype_schedule_holds_nine_flights()
    {
        var schedule = SampleSchedules.Prototype();

        Assert.Equal(9, schedule.Flights.Count);
    }

    [Fact]
    public void The_prototype_schedule_is_valid_for_its_airfield()
    {
        var schedule = SampleSchedules.Prototype();

        var revalidated = Schedule.Create(schedule.Flights, schedule.Airfield);

        Assert.True(revalidated.IsSuccess);
    }

    [Fact]
    public void The_prototype_schedule_mixes_every_aircraft_size_class()
    {
        var schedule = SampleSchedules.Prototype();

        var sizes = schedule.Flights.Select(flight => flight.Size).Distinct().Order();

        Assert.Equal(Enum.GetValues<AircraftSizeClass>(), sizes);
    }

    [Fact]
    public void The_prototype_schedule_uses_more_than_one_airline()
    {
        var schedule = SampleSchedules.Prototype();

        Assert.True(schedule.Flights.Select(flight => flight.Airline).Distinct().Count() > 1);
    }
}
