using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class FlightIndependenceTests
{
    private static Flight FlightAt(int id, int gate, int arrivalHour)
    {
        var arrival = SimulationTime.FromSeconds(arrivalHour * 3_600);

        return new Flight(
            new FlightId(id),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(gate),
            arrival,
            arrival.Plus(Turnaround.MinimumFor(AircraftSizeClass.Medium)).Plus(SimulationTime.FromSeconds(600)));
    }

    private static IReadOnlyList<FlightOutcome> PlayDay(IEnumerable<Flight> flights, ulong seed)
    {
        var schedule = Schedule.Create(flights, SampleAirfields.Prototype()).Value;
        var day = new DaySimulation(schedule, DayRules.Default, seed);
        day.RunToEnd();

        return day.Outcomes;
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    [InlineData(5UL)]
    [InlineData(6UL)]
    [InlineData(7UL)]
    [InlineData(8UL)]
    public void Adding_an_unrelated_flight_does_not_change_another_flights_day(ulong seed)
    {
        var morning = FlightAt(id: 1, gate: 1, arrivalHour: 8);
        var evening = FlightAt(id: 2, gate: 2, arrivalHour: 20);

        var alone = PlayDay([morning], seed).Single();
        var together = PlayDay([morning, evening], seed).Single(outcome => outcome.Flight == morning.Id);

        Assert.Equal(TestOutcomes.Describe(alone), TestOutcomes.Describe(together));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    public void Removing_an_unrelated_flight_does_not_change_another_flights_day(ulong seed)
    {
        var morning = FlightAt(id: 1, gate: 1, arrivalHour: 8);
        var noon = FlightAt(id: 2, gate: 2, arrivalHour: 12);
        var evening = FlightAt(id: 3, gate: 3, arrivalHour: 20);

        var all = PlayDay([morning, noon, evening], seed).Single(outcome => outcome.Flight == evening.Id);
        var withoutNoon = PlayDay([morning, evening], seed).Single(outcome => outcome.Flight == evening.Id);

        Assert.Equal(TestOutcomes.Describe(all), TestOutcomes.Describe(withoutNoon));
    }
}
