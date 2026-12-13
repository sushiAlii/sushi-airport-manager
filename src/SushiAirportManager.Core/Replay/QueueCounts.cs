namespace SushiAirportManager.Core.Replay;

public sealed record QueueCounts(int Airborne, int WaitingForGate, int QueuedForTakeoff, int AtGates);
