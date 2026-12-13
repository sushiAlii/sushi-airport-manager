using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

internal static class TestSchedules
{
    private static readonly AircraftSizeClass[] _allClasses = Enum.GetValues<AircraftSizeClass>();

    public static Schedule Burst(int flightCount)
    {
        var flights = Enumerable.Range(1, flightCount).Select(number => new Flight(
            new FlightId(number),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            new GateId(number),
            SimulationTime.FromSeconds(6 * 3_600),
            SimulationTime.FromSeconds((6 * 3_600) + (45 * 60))));

        return Schedule.Create(flights, TestAirfields.ManyGates(flightCount)).Value;
    }

    public static Schedule Busy(ulong seed, int flightCount, int airlines = 1)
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
                var candidate = new Flight(new FlightId(number), new AirlineId(1 + (number % airlines)), size, new GateId(gate), arrival, departure);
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
}
