using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Runways;

public sealed record RunwayTimings(
    IReadOnlyDictionary<AircraftSizeClass, SimulationTime> ArrivalOccupancy,
    IReadOnlyDictionary<AircraftSizeClass, SimulationTime> DepartureOccupancy,
    SimulationTime ApproachSpacing)
{
    public static RunwayTimings Default { get; } = new(
        ArrivalOccupancy: OccupancyOf(light: 45, medium: 55, heavy: 65, super: 75),
        DepartureOccupancy: OccupancyOf(light: 40, medium: 45, heavy: 55, super: 65),
        ApproachSpacing: SimulationTime.FromSeconds(90));

    public SimulationTime OccupancyFor(MovementKind kind, AircraftSizeClass size) =>
        OccupancyTableFor(kind).TryGetValue(size, out var occupancy)
            ? occupancy
            : throw new ArgumentOutOfRangeException(nameof(size), size, null);

    private IReadOnlyDictionary<AircraftSizeClass, SimulationTime> OccupancyTableFor(MovementKind kind) =>
        kind switch
        {
            MovementKind.Arrival => ArrivalOccupancy,
            MovementKind.Departure => DepartureOccupancy,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

    private static Dictionary<AircraftSizeClass, SimulationTime> OccupancyOf(
        double light,
        double medium,
        double heavy,
        double super) =>
        new()
        {
            [AircraftSizeClass.Light] = SimulationTime.FromSeconds(light),
            [AircraftSizeClass.Medium] = SimulationTime.FromSeconds(medium),
            [AircraftSizeClass.Heavy] = SimulationTime.FromSeconds(heavy),
            [AircraftSizeClass.Super] = SimulationTime.FromSeconds(super),
        };
}
