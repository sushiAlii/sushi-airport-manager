namespace SushiAirportManager.Core.Reputation;

public sealed record ReputationSummary(int OnTime, int Late, int Diverted)
{
    public int Total => OnTime + Late + Diverted;
}
