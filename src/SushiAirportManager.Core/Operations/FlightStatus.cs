namespace SushiAirportManager.Core.Operations;

public enum FlightStatus
{
    Scheduled,
    Inbound,
    HoldingForGate,
    AtGate,
    Outbound,
    Departed,
    Diverted,
}
