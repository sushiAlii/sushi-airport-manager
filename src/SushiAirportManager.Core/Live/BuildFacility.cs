using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Live;

public sealed record BuildFacility(SiteId Site, AircraftSizeClass? GateSize) : AirportCommand;
