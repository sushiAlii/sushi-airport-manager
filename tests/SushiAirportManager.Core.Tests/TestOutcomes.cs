using SushiAirportManager.Core.Operations;

namespace SushiAirportManager.Core.Tests;

internal static class TestOutcomes
{
    public static string Describe(FlightOutcome outcome) =>
        string.Join(
            "|",
            outcome.Flight.Value,
            outcome.Status,
            outcome.ActualGate?.Value,
            outcome.Landing?.Milliseconds,
            outcome.InBlock?.Milliseconds,
            outcome.OffBlock?.Milliseconds,
            outcome.Takeoff?.Milliseconds,
            string.Join(",", outcome.Delays.Select(delay => $"{delay.Cause}:{delay.Duration.Milliseconds}")));
}
