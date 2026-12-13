using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class LiveSnapshotLookupTests
{
    private const int MinutesToRun = 24 * 60;
    private const int MinutesUntilTheRushIsOnTheMap = (6 * 60) + 30;

    [Fact]
    public void A_flight_on_the_airfield_is_found_and_one_that_is_not_is_not()
    {
        var airport = TestAirports.Rush();
        TestAirports.RunFor(airport, MinutesUntilTheRushIsOnTheMap);

        var view = airport.View();

        Assert.NotEmpty(view.Markers);
        var onMap = view.Markers[0];
        Assert.Equal(onMap, view.MarkerOf(onMap.Flight));
        Assert.Null(view.MarkerOf(new FlightId(987_654)));
    }

    [Fact]
    public void A_flight_that_has_left_is_no_longer_found()
    {
        var airport = TestAirports.Rush();
        TestAirports.RunFor(airport, MinutesUntilTheRushIsOnTheMap);
        var departing = airport.View().Markers.Select(marker => marker.Flight).First();

        TestAirports.RunFor(airport, MinutesToRun);

        Assert.Null(airport.View().MarkerOf(departing));
    }

    [Fact]
    public void An_empty_snapshot_finds_nothing()
    {
        var empty = new LiveSnapshot(SimulationTime.Zero, [], new QueueCounts(0, 0, 0, 0));

        Assert.Null(empty.MarkerOf(new FlightId(1)));
    }
}
