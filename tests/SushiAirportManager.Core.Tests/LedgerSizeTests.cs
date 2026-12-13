using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class LedgerSizeTests
{
    private const int MinutesToRun = 24 * 60;
    private const int BurstFlights = 40;

    private static Timetable OneFlightOf(AircraftSizeClass size) =>
        Timetable.Create(
            [
                new TimetableSlot(
                    new SlotId(1),
                    new AirlineId(1),
                    size,
                    SampleAirfields.Prototype().Gates.First(gate => gate.MaxSize >= size).Id,
                    SimulationTime.FromSeconds(6 * 3_600),
                    SimulationTime.FromSeconds(8 * 3_600)),
            ],
            SampleAirfields.Prototype()).Value;

    [Theory]
    [InlineData(AircraftSizeClass.Light)]
    [InlineData(AircraftSizeClass.Medium)]
    [InlineData(AircraftSizeClass.Heavy)]
    public void Landing_and_departure_entries_carry_the_aircraft_size(AircraftSizeClass size)
    {
        var airport = TestAirports.Live(OneFlightOf(size), DayRules.Calm, TestAirports.Seed);

        TestAirports.RunFor(airport, MinutesToRun);

        Assert.Equal(size, Assert.Single(airport.Ledger.OfType<FlightLanded>()).Size);
        Assert.Equal(size, Assert.Single(airport.Ledger.OfType<FlightDeparted>()).Size);
    }

    [Fact]
    public void A_diversion_entry_carries_the_aircraft_size()
    {
        var airport = TestAirports.Live(TestAirports.TimetableOf(TestSchedules.Burst(BurstFlights)), DayRules.Calm, 1);

        TestAirports.RunFor(airport, MinutesToRun);

        var diverted = airport.Ledger.OfType<FlightDiverted>().ToList();
        Assert.NotEmpty(diverted);
        Assert.All(diverted, entry => Assert.Equal(AircraftSizeClass.Medium, entry.Size));
    }
}
