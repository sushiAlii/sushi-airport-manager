using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class ValidatedLayoutDayTests
{
    private static SimulationTime Hours(int hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static DaySimulation DayOn(Airfield airfield)
    {
        var flights = airfield.Gates.Select(gate => new Flight(
            new FlightId(gate.Id.Value),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            gate.Id,
            Hours(6),
            Hours(8)));

        return new DaySimulation(Schedule.Create(flights, airfield).Value, DayRules.Calm, seed: 1);
    }

    [Fact]
    public void Every_validated_random_layout_runs_a_full_day_without_breaking()
    {
        var validated = 0;

        foreach (var seed in Enumerable.Range(1, 400))
        {
            var created = Airfield.Create(RandomLayouts.Draft((ulong)seed));

            if (!created.IsSuccess)
            {
                continue;
            }

            validated++;
            var day = DayOn(created.Value);

            var error = Record.Exception(day.RunToEnd);

            Assert.True(error is null, $"layout {seed}: {error?.Message}");
            Assert.All(day.Outcomes, outcome => Assert.Equal(FlightStatus.Departed, outcome.Status));
        }

        Assert.True(validated > 20, $"only {validated} random layouts validated");
    }
}
