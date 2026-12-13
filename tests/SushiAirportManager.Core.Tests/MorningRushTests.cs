using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;

namespace SushiAirportManager.Core.Tests;

public sealed class MorningRushTests
{
    private static DaySimulation CalmDay()
    {
        var day = new DaySimulation(SampleSchedules.MorningRush(), DayRules.Calm, seed: 1);
        day.RunToEnd();
        return day;
    }

    [Fact]
    public void The_rush_is_twelve_flights_in_three_waves_of_four()
    {
        var flights = SampleSchedules.MorningRush().Flights;

        Assert.Equal(12, flights.Count);
        Assert.Equal([4, 4, 4], flights.GroupBy(flight => flight.Arrival).Select(wave => wave.Count()));
    }

    [Fact]
    public void Every_gate_serves_one_flight_in_each_wave()
    {
        var flights = SampleSchedules.MorningRush().Flights;

        Assert.All(flights.GroupBy(flight => flight.Arrival), wave => Assert.Equal(4, wave.Select(flight => flight.Gate).Distinct().Count()));
    }

    [Fact]
    public void The_rush_uses_several_airlines()
    {
        Assert.Equal(3, SampleSchedules.MorningRush().Flights.Select(flight => flight.Airline).Distinct().Count());
    }

    [Fact]
    public void Arrivals_queue_for_the_runway_in_the_rush()
    {
        var day = CalmDay();

        Assert.Contains(day.Outcomes, outcome => outcome.Landing > outcome.ArrivalRequested);
    }

    [Fact]
    public void Departures_queue_for_takeoff_in_the_rush()
    {
        var day = CalmDay();

        Assert.Contains(day.Outcomes, outcome => outcome.Takeoff > outcome.DepartureRequested);
    }

    [Fact]
    public void Every_flight_in_the_rush_gets_away_on_a_calm_day()
    {
        var day = CalmDay();

        Assert.All(day.Outcomes, outcome => Assert.Equal(FlightStatus.Departed, outcome.Status));
    }
}
