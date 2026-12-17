using SushiAirportManager.Core.Aircraft;

namespace SushiAirportManager.Core.Finance;

public sealed record BuildUnlocks(int Light, int Medium, int Heavy, int Super, int Taxiway)
{
    public static BuildUnlocks Default { get; } = new(Light: 0, Medium: 0, Heavy: 5_500, Super: 7_000, Taxiway: 0);

    public int GateRequirementFor(AircraftSizeClass size) =>
        size switch
        {
            AircraftSizeClass.Light => Light,
            AircraftSizeClass.Medium => Medium,
            AircraftSizeClass.Heavy => Heavy,
            AircraftSizeClass.Super => Super,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        };
}
