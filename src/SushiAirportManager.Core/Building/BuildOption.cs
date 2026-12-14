using SushiAirportManager.Core.Aircraft;

namespace SushiAirportManager.Core.Building;

public sealed record BuildOption(AircraftSizeClass? Size, string Label, bool CanBuild, string Reason);
