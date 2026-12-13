using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class RunwayCapacityTests
{
    private static readonly SimulationTime _anHour = SimulationTime.FromSeconds(3_600);
    private static readonly SimulationTime _endOfDay = SimulationTime.FromSeconds(86_400);
    private static readonly AircraftSizeClass[] _allClasses = Enum.GetValues<AircraftSizeClass>();

    private static IReadOnlyList<RunwayMovement> Run(Airfield airfield, IEnumerable<MovementRequest> requests)
    {
        var simulation = new RunwaySimulation(airfield, RunwayTimings.Default, _ => { });

        foreach (var request in requests)
        {
            simulation.Request(request);
        }

        simulation.RunUntil(_endOfDay);
        return simulation.Movements;
    }

    private static int StartedInTheFirstHour(IEnumerable<MovementRequest> requests) =>
        Run(SampleAirfields.Prototype(), requests).Count(movement => movement.Start < _anHour);

    private static IEnumerable<MovementRequest> Saturated(
        MovementKind kind,
        Func<int, AircraftSizeClass> sizeOf,
        int count = 100) =>
        Enumerable
            .Range(1, count)
            .Select(number => new MovementRequest(new FlightId(number), kind, sizeOf(number), SimulationTime.Zero));

    private static IReadOnlyList<MovementRequest> RandomRequests(ulong seed, int count)
    {
        var random = new SeededRandom(seed);

        return
        [
            .. Enumerable.Range(1, count).Select(number => new MovementRequest(
                new FlightId(number),
                random.NextInt(2) == 0 ? MovementKind.Arrival : MovementKind.Departure,
                _allClasses[random.NextInt(_allClasses.Length)],
                SimulationTime.FromSeconds(random.NextInt(7_200)))),
        ];
    }

    private static SimulationTime RequiredGap(RunwayMovement previous, RunwayMovement next)
    {
        var occupancy = RunwayTimings.Default.OccupancyFor(previous.Request.Kind, previous.Request.Size);
        var wake = WakeSeparationTable.MinimumGap(previous.Request.Size, next.Request.Size);
        var gap = occupancy >= wake ? occupancy : wake;
        var bothArrivals = previous.Request.Kind == MovementKind.Arrival && next.Request.Kind == MovementKind.Arrival;

        return bothArrivals && RunwayTimings.Default.ApproachSpacing > gap
            ? RunwayTimings.Default.ApproachSpacing
            : gap;
    }

    [Fact]
    public void A_saturated_queue_of_medium_departures_clears_60_an_hour() =>
        Assert.Equal(60, StartedInTheFirstHour(Saturated(MovementKind.Departure, _ => AircraftSizeClass.Medium)));

    [Fact]
    public void A_saturated_queue_of_medium_arrivals_clears_40_an_hour() =>
        Assert.Equal(40, StartedInTheFirstHour(Saturated(MovementKind.Arrival, _ => AircraftSizeClass.Medium)));

    [Fact]
    public void Alternating_heavy_and_light_departures_clear_fewer_than_medium_ones()
    {
        var mixed = StartedInTheFirstHour(Saturated(
            MovementKind.Departure,
            number => number % 2 == 1 ? AircraftSizeClass.Heavy : AircraftSizeClass.Light));

        Assert.Equal(40, mixed);
    }

    [Fact]
    public void A_second_runway_doubles_the_saturated_departure_rate()
    {
        var requests = Saturated(MovementKind.Departure, _ => AircraftSizeClass.Medium, count: 200).ToList();

        var started = Run(TestAirfields.TwoRunways(), requests).Count(movement => movement.Start < _anHour);

        Assert.Equal(120, started);
    }

    [Fact]
    public void The_same_seed_gives_the_same_day()
    {
        var first = Run(TestAirfields.TwoRunways(), RandomRequests(seed: 42, count: 200));
        var second = Run(TestAirfields.TwoRunways(), RandomRequests(seed: 42, count: 200));

        Assert.Equal(first, second);
    }

    [Fact]
    public void Every_request_is_assigned_exactly_once()
    {
        var requests = RandomRequests(seed: 7, count: 200);

        var movements = Run(TestAirfields.TwoRunways(), requests);

        Assert.Equal(
            requests.Select(request => request.Flight.Value).Order(),
            movements.Select(movement => movement.Request.Flight.Value).Order());
    }

    [Fact]
    public void No_movement_starts_before_it_was_requested()
    {
        var movements = Run(TestAirfields.TwoRunways(), RandomRequests(seed: 11, count: 200));

        Assert.All(movements, movement => Assert.True(movement.Start >= movement.Request.RequestedAt));
    }

    [Fact]
    public void Consecutive_movements_on_a_runway_respect_the_required_gap()
    {
        var movements = Run(TestAirfields.TwoRunways(), RandomRequests(seed: 23, count: 200));

        foreach (var onRunway in movements.GroupBy(movement => movement.Runway))
        {
            var ordered = onRunway.OrderBy(movement => movement.Start).ToList();

            foreach (var (previous, next) in ordered.Zip(ordered.Skip(1)))
            {
                Assert.True(
                    next.Start.Milliseconds - previous.Start.Milliseconds >= RequiredGap(previous, next).Milliseconds,
                    $"{previous.Request.Flight} then {next.Request.Flight} on {onRunway.Key}");
            }
        }
    }
}
